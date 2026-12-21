using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Sela.App.Shell;

namespace Sela.App;

public partial class App : Application
{
    private readonly CancellationTokenSource stopping = new();
    private readonly List<Task> backgroundWork = [];
    private readonly Stack<IDisposable> ownedServices = [];
    private Task? shutdownTask;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Compose application-owned services here as each feature is added.
        var window = new MainWindow();
        MainWindow = window;
        window.Closing += OnShellClosing;
        window.Show();
    }

    internal T OwnService<T>(T service) where T : IDisposable
    {
        EnsureRunning();
        ownedServices.Push(service);
        return service;
    }

    internal void StartBackgroundWork(Func<CancellationToken, Task> runAsync)
    {
        EnsureRunning();
        backgroundWork.Add(Task.Run(() => runAsync(stopping.Token)));
    }

    private void EnsureRunning()
    {
        Dispatcher.VerifyAccess();
        if (shutdownTask is not null || stopping.IsCancellationRequested)
        {
            throw new InvalidOperationException("Sela is shutting down.");
        }
    }

    private async void OnShellClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        await RequestShutdownAsync();
    }

    internal Task RequestShutdownAsync()
    {
        Dispatcher.VerifyAccess();
        return shutdownTask ??= ShutdownAsync();
    }

    private async Task ShutdownAsync()
    {
        // Let the first Closing event return before calling WPF Shutdown.
        await Task.Yield();

        var exitCode = 0;
        try
        {
            await stopping.CancelAsync();
        }
        catch (Exception exception)
        {
            Trace.TraceError("Failed to cancel Sela background work: {0}", exception);
            exitCode = 1;
        }

        var completion = Task.WhenAll(backgroundWork);
        try
        {
            await completion;
        }
        catch (OperationCanceledException) when (completion.IsCanceled)
        {
            // Background services acknowledge the application shutdown token.
        }
        catch (Exception exception)
        {
            Trace.TraceError("Sela background work failed: {0}", exception);
            exitCode = 1;
        }

        while (ownedServices.TryPop(out var service))
        {
            try
            {
                service.Dispose();
            }
            catch (Exception exception)
            {
                Trace.TraceError("Failed to dispose a Sela service: {0}", exception);
                exitCode = 1;
            }
        }

        stopping.Dispose();
        if (MainWindow is { } window)
        {
            window.Closing -= OnShellClosing;
        }

        Shutdown(exitCode);
    }
}
