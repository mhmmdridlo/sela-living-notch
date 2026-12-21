using System.Diagnostics;

namespace Sela.App.Platform;

internal sealed class ApplicationLifetime
{
    private readonly CancellationTokenSource stopping = new();
    private readonly List<Task> backgroundWork = [];
    private readonly Stack<IDisposable> ownedServices = [];

    internal T OwnService<T>(T service) where T : IDisposable
    {
        ownedServices.Push(service);
        return service;
    }

    internal void StartBackgroundWork(Func<CancellationToken, Task> runAsync)
    {
        var token = stopping.Token;
        backgroundWork.Add(Task.Run(() => runAsync(token)));
    }

    internal async Task<int> StopAsync()
    {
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
            // Workers acknowledge the application shutdown token.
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
        return exitCode;
    }
}
