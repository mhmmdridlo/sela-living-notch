using System.Windows.Controls;

namespace Sela.App.Features.Prayer;

public partial class PrayerPanel : UserControl
{
    private IReadOnlyList<PrayerTime>? shown;

    public PrayerPanel()
    {
        InitializeComponent();
    }

    internal void Update(PrayerSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            shown = null;
            Times.ItemsSource = null;
            ScheduleHeading.Text = "Pilih kota dan metode di Pengaturan.";
            NextSection.Visibility = System.Windows.Visibility.Collapsed;
            return;
        }

        NextSection.Visibility = System.Windows.Visibility.Visible;
        var city = PrayerCatalog.Cities.FirstOrDefault(item => item.Id == snapshot.Location.CityId)?.Label
            ?? snapshot.Location.CityId;
        ScheduleHeading.Text = $"{city} · {snapshot.LocalDate:dd MMM yyyy}";
        if (!ReferenceEquals(shown, snapshot.Today))
        {
            shown = snapshot.Today;
            Times.ItemsSource = shown.Select(time => new Row(
                time.Name, TimeZoneInfo.ConvertTime(time.Utc, snapshot.Zone).ToString("HH:mm"))).ToArray();
        }

        var duration = TimeSpan.FromSeconds(Math.Ceiling(snapshot.Remaining.TotalSeconds));
        NextName.Text = snapshot.Next.Name;
        var localTime = TimeZoneInfo.ConvertTime(snapshot.Next.Utc, snapshot.Zone);
        NextPrayer.Text = $"{localTime:HH:mm}  ·  {(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}";
        System.Windows.Automation.AutomationProperties.SetName(NextPrayer,
            $"Pukul {localTime:HH:mm}, tersisa {(int)duration.TotalHours} jam {duration.Minutes} menit {duration.Seconds} detik");
    }

    private sealed record Row(string Name, string LocalTime);
}
