using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Sela.App.Storage;

namespace Sela.App.Features.Prayer;

internal sealed class PrayerReminder : IDisposable
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromMinutes(15);
    private readonly PrayerSchedule schedule;
    private readonly Func<PrayerSettings> settings;
    private readonly PrayerReminderLedger ledger;
    private readonly Action<PrayerOccurrence> notify;
    private readonly TimeProvider clock;
    private readonly DispatcherTimer ticker = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromSeconds(1)
    };
    private PrayerOccurrence? lastChecked;
    private DateTimeOffset retryAfter;

    internal PrayerReminder(PrayerSchedule schedule, Func<PrayerSettings> settings,
        PrayerReminderLedger ledger, Action<PrayerOccurrence> notify, TimeProvider? clock = null)
    {
        this.schedule = schedule;
        this.settings = settings;
        this.ledger = ledger;
        this.notify = notify;
        this.clock = clock ?? TimeProvider.System;
        ticker.Tick += OnTick;
        ticker.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var preferences = settings();
        var now = clock.GetUtcNow();
        if (!preferences.RemindersEnabled || now < retryAfter ||
            Due(schedule.Read(preferences, now), now) is not { } occurrence || occurrence == lastChecked)
        {
            return;
        }

        try
        {
            var claimed = ledger.TryClaim(occurrence);
            lastChecked = occurrence;
            if (claimed)
            {
                notify(occurrence);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            retryAfter = now.AddSeconds(15);
            Trace.TraceWarning("Could not save Sela prayer reminder: {0}", error.Message);
        }
    }

    internal static PrayerOccurrence? Due(PrayerSnapshot? snapshot, DateTimeOffset now)
    {
        var latest = snapshot?.Today.LastOrDefault(time => time.Utc <= now);
        return snapshot is not null && latest is not null && now - latest.Utc <= GracePeriod
            ? new PrayerOccurrence(snapshot.Location.CityId, snapshot.LocalDate, latest.Name)
            : null;
    }

    public void Dispose()
    {
        ticker.Stop();
        ticker.Tick -= OnTick;
    }
}
