using Sela.App.Storage;

namespace Sela.App.Features.Prayer;

internal sealed record PrayerSnapshot(PrayerLocation Location, TimeZoneInfo Zone, DateOnly LocalDate,
    IReadOnlyList<PrayerTime> Today, PrayerTime Next, TimeSpan Remaining);

internal sealed class PrayerSchedule
{
    internal PrayerSnapshot? Read(PrayerSettings settings, DateTimeOffset now)
    {
        if (settings.Location is not { } location || PrayerCatalog.FindMethod(settings.MethodId) is not { } method ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(location.TimeZoneId, out var zone))
        {
            return null;
        }

        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var today = PrayerCalculator.Calculate(location, method, date);
        var next = today.FirstOrDefault(time => time.Utc > now)
            ?? PrayerCalculator.Calculate(location, method, date.AddDays(1))[0];
        return new PrayerSnapshot(location, zone, date, today, next, next.Utc - now);
    }
}
