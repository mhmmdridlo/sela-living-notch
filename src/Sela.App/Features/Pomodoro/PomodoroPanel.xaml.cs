using System.Windows;
using System.Windows.Controls;

namespace Sela.App.Features.Pomodoro;

public partial class PomodoroPanel : UserControl
{
    private PomodoroTimer? timer;

    public PomodoroPanel()
    {
        InitializeComponent();
    }

    internal void Update(PomodoroTimer pomodoro)
    {
        timer = pomodoro;
        PhasePicker.SelectedIndex = (int)pomodoro.Phase;
        PhasePicker.IsEnabled = pomodoro.State == PomodoroState.Idle;
        var remaining = TimeSpan.FromSeconds(Math.Ceiling(pomodoro.Remaining.TotalSeconds));
        Countdown.Text = $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";
        PrimaryButton.Content = pomodoro.State switch
        {
            PomodoroState.Running => "Jeda",
            PomodoroState.Paused => "Lanjut",
            _ => "Mulai"
        };
        ResetButton.IsEnabled = pomodoro.State != PomodoroState.Idle;
        CompletionText.Text = pomodoro.CompletedPhase switch
        {
            PomodoroPhase.Focus => "Fokus selesai. Istirahat siap dimulai.",
            PomodoroPhase.Break => "Istirahat selesai. Fokus siap dimulai.",
            _ => ""
        };
        CompletionText.Visibility = pomodoro.CompletedPhase is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnPhaseChanged(object sender, SelectionChangedEventArgs e)
    {
        if (timer is { } pomodoro && PhasePicker.SelectedIndex >= 0 &&
            PhasePicker.SelectedIndex != (int)pomodoro.Phase)
        {
            pomodoro.SelectPhase((PomodoroPhase)PhasePicker.SelectedIndex);
            Update(pomodoro);
        }
    }

    private void OnPrimary(object sender, RoutedEventArgs e)
    {
        if (timer is not { } pomodoro)
        {
            return;
        }

        if (pomodoro.State == PomodoroState.Running)
        {
            pomodoro.Pause();
        }
        else
        {
            pomodoro.StartOrResume();
        }

        Update(pomodoro);
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        if (timer is { } pomodoro)
        {
            pomodoro.Reset();
            Update(pomodoro);
        }
    }
}
