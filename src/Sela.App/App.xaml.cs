using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using Sela.App.Features.Media;
using Sela.App.Features.Performance;
using Sela.App.Features.Pomodoro;
using Sela.App.Features.Todo;
using Sela.App.Features.Shelf;
using Sela.App.Features.Prayer;
using Sela.App.Platform;
using Sela.App.Shell;
using Sela.App.Storage;

namespace Sela.App;

public partial class App : Application
{
    private readonly ApplicationLifetime lifetime = new();
    private Task? shutdownTask;
    private readonly DirectoryInfo? dataDirectory;

    public App()
    {
    }

    internal App(DirectoryInfo dataDirectory)
    {
        this.dataDirectory = dataDirectory;
    }

    private DirectoryInfo GetDataDirectory() => dataDirectory ?? LocalDataDirectory.EnsureExists();

    internal SelaSettings Settings { get; private set; } = SelaSettings.Defaults;
    internal PerformanceSampler? Performance { get; private set; }
    internal MediaSessionService Media { get; } = new();
    internal PomodoroTimer? Pomodoro { get; private set; }
    internal TodoList? Todos { get; private set; }
    internal ShelfList? Shelf { get; private set; }
    internal PrayerSchedule Prayer { get; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var result = new SettingsStore(GetDataDirectory()).Load();
            Settings = result.Settings;
            if (result.Status is not (SettingsLoadStatus.Loaded or SettingsLoadStatus.Missing))
            {
                Trace.TraceWarning("Using default Sela settings: {0}. Existing file was preserved.", result.Status);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError("Could not initialize Sela's local data directory: {0}", exception.Message);
        }

        var performance = OwnService(new PerformanceSampler(Settings.Performance.GpuAdapterId));
        Performance = performance;
        StartBackgroundWork(performance.RunAsync);
        StartBackgroundWork(Media.RunAsync);

        Pomodoro = new PomodoroTimer(Settings.Pomodoro, TimeProvider.System);
        try
        {
            Todos = new TodoList(new TodoStore(GetDataDirectory()));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Could not load Sela tasks: {0}", error.Message);
        }

        try
        {
            Shelf = new ShelfList(new ShelfStore(GetDataDirectory()));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Could not load Sela Shelf: {0}", error.Message);
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Closing += OnShellClosing;
        window.Show();
        var tray = OwnService(new TrayIcon(
            () => window.IsVisible, window.ToggleOverlayVisibility, window.ShowSettings, RequestShutdownAsync));
        OwnService(new PomodoroReminder(Pomodoro, phase =>
            tray.ShowReminder("Pomodoro Sela", phase == PomodoroPhase.Focus
                ? "Fokus selesai. Mulai istirahat saat siap."
                : "Istirahat selesai. Mulai fokus saat siap.")));
        if (Todos is { } tasks)
        {
            OwnService(new TodoReminder(tasks, due =>
            {
                var titles = string.Join(", ", due.Take(3).Select(task =>
                    task.Title.Length > 52 ? task.Title[..49] + "..." : task.Title));
                if (due.Count > 3)
                {
                    titles += $" dan {due.Count - 3} lainnya";
                }

                tray.ShowReminder(due.Count == 1 ? "Tugas jatuh tempo" : $"{due.Count} tugas jatuh tempo", titles);
            }));
        }

        try
        {
            var ledger = new PrayerReminderLedger(GetDataDirectory());
            OwnService(new PrayerReminder(Prayer, () => Settings.Prayer, ledger, occurrence =>
                tray.ShowReminder("Jadwal salat", $"Waktu {occurrence.Name} telah masuk.")));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Could not initialize Sela prayer reminders: {0}", error.Message);
        }
    }

    internal Task SaveSettingsAsync(SelaSettings settings) =>
        new SettingsStore(GetDataDirectory()).SaveAsync(JsonSerializer.SerializeToElement(settings, JsonSerializerOptions.Web));

    internal void ApplySettings(SelaSettings settings)
    {
        Settings = settings;
        Performance?.UpdateGpuPreference(settings.Performance.GpuAdapterId);
        Pomodoro?.UpdateSettings(settings.Pomodoro);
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
