using Sela.App.Storage;

namespace Sela.App.Features.Pomodoro;

internal enum PomodoroPhase { Focus, Break }
internal enum PomodoroState { Idle, Running, Paused }

internal sealed class PomodoroTimer(PomodoroSettings settings, TimeProvider clock)
{
    private DateTimeOffset deadline;
    private TimeSpan pausedRemaining;

    internal PomodoroState State { get; private set; }
    internal PomodoroPhase Phase { get; private set; }

    internal TimeSpan Remaining => State switch
    {
        PomodoroState.Running => RunningRemaining(),
        PomodoroState.Paused => pausedRemaining,
        _ => TimeSpan.FromMinutes(Phase == PomodoroPhase.Focus ? settings.FocusMinutes : settings.BreakMinutes)
    };

    private TimeSpan RunningRemaining()
    {
        var remaining = deadline - clock.GetUtcNow();
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    internal void UpdateSettings(PomodoroSettings preferences) => settings = preferences;

    internal void SelectPhase(PomodoroPhase phase)
    {
        if (State == PomodoroState.Idle)
        {
            Phase = phase;
        }
    }

    internal void StartOrResume()
    {
        if (State != PomodoroState.Running)
        {
            deadline = clock.GetUtcNow() + Remaining;
            State = PomodoroState.Running;
        }
    }

    internal void Pause()
    {
        if (State == PomodoroState.Running && Remaining is { Ticks: > 0 } remaining)
        {
            pausedRemaining = remaining;
            State = PomodoroState.Paused;
        }
    }

    internal void Reset()
    {
        deadline = default;
        pausedRemaining = default;
        State = PomodoroState.Idle;
    }
}
