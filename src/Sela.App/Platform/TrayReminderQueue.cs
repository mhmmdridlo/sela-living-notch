using System.Windows.Threading;

namespace Sela.App.Platform;

internal sealed class TrayReminderQueue : IDisposable
{
    private readonly Queue<(string Title, string Message)> pending = new();
    private readonly DispatcherTimer fallback = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromSeconds(30)
    };
    private readonly Action<string, string> display;
    private bool showing;

    internal TrayReminderQueue(Action<string, string> display)
    {
        this.display = display;
        fallback.Tick += OnFallback;
    }

    internal void Enqueue(string title, string message)
    {
        pending.Enqueue((title, message));
        if (!showing)
        {
            ShowNext();
        }
    }

    internal void CompleteCurrent()
    {
        fallback.Stop();
        showing = false;
        ShowNext();
    }

    private void ShowNext()
    {
        if (!pending.TryDequeue(out var message))
        {
            return;
        }

        showing = true;
        fallback.Start();
        display(message.Title, message.Message);
    }

    private void OnFallback(object? sender, EventArgs e) => CompleteCurrent();

    public void Dispose()
    {
        fallback.Stop();
        fallback.Tick -= OnFallback;
        pending.Clear();
        showing = false;
    }
}
