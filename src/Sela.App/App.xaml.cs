using System.ComponentModel;
using System.Windows;
using Sela.App.Platform;
using Sela.App.Shell;

namespace Sela.App;

public partial class App : Application
{
    private readonly ApplicationLifetime lifetime = new();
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
        return lifetime.OwnService(service);
    }

    internal void StartBackgroundWork(Func<CancellationToken, Task> runAsync)
    {
        EnsureRunning();
        lifetime.StartBackgroundWork(runAsync);
    }

    private void EnsureRunning()
    {
        Dispatcher.VerifyAccess();
        if (shutdownTask is not null)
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
        return Dispatcher.CheckAccess()
            ? GetOrStartShutdown()
            : Dispatcher.InvokeAsync(GetOrStartShutdown).Task.Unwrap();
    }

    private Task GetOrStartShutdown() => shutdownTask ??= ShutdownAsync();

    private async Task ShutdownAsync()
    {
        // Let the first Closing event return before calling WPF Shutdown.
        await Task.Yield();
        Dispatcher.VerifyAccess();

        var window = MainWindow;
        if (window is not null)
        {
            window.IsEnabled = false;
        }

        var exitCode = await lifetime.StopAsync();

        if (window is not null)
        {
            window.Closing -= OnShellClosing;
        }

        Shutdown(exitCode);
    }
}
