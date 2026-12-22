using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Sela.App.Features.Prayer;
using Sela.App.Platform;
using Sela.App.Storage;

namespace Sela.App.Shell;

public partial class SettingsWindow : Window
{
    private readonly SelaSettings current;
    private readonly Func<SelaSettings, Task> save;
    private bool saving;

    internal SettingsWindow(SelaSettings settings, Func<SelaSettings, Task> save)
    {
        current = settings;
        this.save = save;
        InitializeComponent();

        Populate(MonitorPicker, "Monitor utama",
            MonitorService.Enumerate().Select(monitor => new Choice(monitor.Id, monitor.Label)),
            settings.Overlay.MonitorId);
        Populate(GpuPicker, "Otomatis",
            GpuAdapterDiscovery.Enumerate().Select(adapter => new Choice(adapter.Id, adapter.Label)),
            settings.Performance.GpuAdapterId);
        PositionSlider.Value = settings.Overlay.HorizontalPosition;
        FocusMinutesInput.Text = settings.Pomodoro.FocusMinutes.ToString();
        BreakMinutesInput.Text = settings.Pomodoro.BreakMinutes.ToString();
        Populate(PrayerCityPicker, "Belum dipilih",
            PrayerCatalog.Cities.Select(city => new Choice(city.Id, city.Label)), settings.Prayer.Location?.CityId);
        Populate(PrayerMethodPicker, "Belum dipilih",
            PrayerCatalog.Methods.Select(method => new Choice(method.Id, method.Label)), settings.Prayer.MethodId ?? "kemenag");
        PrayerReminderInput.IsChecked = settings.Prayer.RemindersEnabled;
        PrayerCityPicker.SelectionChanged += (_, _) => UpdatePrayerReminder();
        PrayerMethodPicker.SelectionChanged += (_, _) => UpdatePrayerReminder();
        UpdatePrayerReminder();
    }

    internal SelaSettings? SavedSettings { get; private set; }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel |= saving;
    }

    private async void SaveSettings(object sender, RoutedEventArgs e)
    {
        if (!TryReadDuration(FocusMinutesInput, out var focusMinutes) ||
            !TryReadDuration(BreakMinutesInput, out var breakMinutes))
        {
            return;
        }

        var cityId = ((Choice)PrayerCityPicker.SelectedItem).Id;
        var location = PrayerCatalog.Cities.FirstOrDefault(city => city.Id == cityId)?.Location;
        if (location is null && cityId == current.Prayer.Location?.CityId)
        {
            location = current.Prayer.Location;
        }

        var methodId = ((Choice)PrayerMethodPicker.SelectedItem).Id;
        if (location is not null && PrayerCatalog.FindMethod(methodId) is null)
        {
            SaveStatus.Text = "Pilih metode perhitungan untuk kota Prayer.";
            SaveStatus.Visibility = Visibility.Visible;
            PrayerMethodPicker.Focus();
            return;
        }

        var updated = current with
        {
            Overlay = new OverlaySettings(((Choice)MonitorPicker.SelectedItem).Id, PositionSlider.Value),
            Performance = new PerformanceSettings(((Choice)GpuPicker.SelectedItem).Id),
            Pomodoro = new PomodoroSettings(focusMinutes, breakMinutes),
            Prayer = new PrayerSettings(location, methodId, PrayerReminderInput.IsChecked == true && location is not null)
        };

        SetSaving(true);
        SaveStatus.Visibility = Visibility.Collapsed;
        try
        {
            await save(updated);
            SavedSettings = updated;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SaveStatus.Text = "Pengaturan gagal disimpan. File sebelumnya dipertahankan.";
            SaveStatus.Visibility = Visibility.Visible;
        }
        finally
        {
            SetSaving(false);
        }

        if (SavedSettings is not null)
        {
            DialogResult = true;
        }
    }

    private void UpdatePrayerReminder()
    {
        var canRemind = PrayerCityPicker.SelectedItem is Choice { Id: not null } &&
            PrayerMethodPicker.SelectedItem is Choice method && PrayerCatalog.FindMethod(method.Id) is not null;
        PrayerReminderInput.IsEnabled = canRemind;
        if (!canRemind)
        {
            PrayerReminderInput.IsChecked = false;
        }
    }

    private bool TryReadDuration(TextBox input, out int value)
    {
        if (int.TryParse(input.Text, out value) && PomodoroSettings.IsValidDuration(value))
        {
            return true;
        }

        SaveStatus.Text = "Durasi Pomodoro harus berupa bilangan bulat antara 1 dan 180 menit.";
        SaveStatus.Visibility = Visibility.Visible;
        input.Focus();
        input.SelectAll();
        return false;
    }

    private void SetSaving(bool value)
    {
        saving = value;
        SaveButton.IsEnabled = CancelButton.IsEnabled = !value;
        MonitorPicker.IsEnabled = GpuPicker.IsEnabled = PositionSlider.IsEnabled = PomodoroFields.IsEnabled = PrayerFields.IsEnabled = !value;
    }

    private static void Populate(ComboBox picker, string defaultLabel, IEnumerable<Choice> choices, string? selectedId)
    {
        var options = new List<Choice> { new(null, defaultLabel) };
        options.AddRange(choices);
        var selection = options.FindIndex(choice =>
            string.Equals(choice.Id, selectedId, StringComparison.OrdinalIgnoreCase));
        if (selection < 0)
        {
            selection = options.Count;
            options.Add(new Choice(selectedId, "Pilihan tersimpan tidak tersedia"));
        }

        picker.ItemsSource = options;
        picker.SelectedIndex = selection;
    }

    private sealed record Choice(string? Id, string Label);
}
