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
            NextPrayer.Text = "";
            return;
        }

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
        NextPrayer.Text = $"Berikutnya {snapshot.Next.Name} · {(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}";
    }

    private sealed record Row(string Name, string LocalTime);
}
