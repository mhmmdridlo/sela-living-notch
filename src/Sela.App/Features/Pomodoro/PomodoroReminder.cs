using System.Windows.Threading;

namespace Sela.App.Features.Pomodoro;

internal sealed class PomodoroReminder : IDisposable
{
    private readonly PomodoroTimer timer;
    private readonly Action<PomodoroPhase> notify;
    private readonly DispatcherTimer ticker = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(250)
    };

    internal PomodoroReminder(PomodoroTimer timer, Action<PomodoroPhase> notify)
    {
        this.timer = timer;
        this.notify = notify;
        ticker.Tick += OnTick;
        ticker.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (timer.CompleteIfDue() is { } completed)
        {
            notify(completed);
        }
    }

    public void Dispose()
    {
        ticker.Stop();
        ticker.Tick -= OnTick;
        timer.Reset();
    }
}
