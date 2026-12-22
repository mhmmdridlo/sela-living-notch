using Sela.App.Storage;

namespace Sela.App.Features.Prayer;

internal sealed record PrayerSnapshot(PrayerLocation Location, TimeZoneInfo Zone, DateOnly LocalDate,
    IReadOnlyList<PrayerTime> Today, PrayerTime Next, TimeSpan Remaining);

internal sealed class PrayerSchedule
{
    private CachedSchedule? cache;

    internal PrayerSnapshot? Read(PrayerSettings settings, DateTimeOffset now)
    {
        if (settings.Location is not { } location || PrayerCatalog.FindMethod(settings.MethodId) is not { } method ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(location.TimeZoneId, out var zone))
        {
            cache = null;
            return null;
        }

        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        if (cache is not { } current || current.Location != location || current.Method != method || current.Day != date)
        {
            current = new CachedSchedule(location, method, date,
                Array.AsReadOnly(PrayerCalculator.Calculate(location, method, date)),
                PrayerCalculator.Calculate(location, method, date.AddDays(1))[0]);
            cache = current;
        }

        var next = current.Today.FirstOrDefault(time => time.Utc > now) ?? current.TomorrowFirst;
        return new PrayerSnapshot(location, zone, date, current.Today, next, next.Utc - now);
    }

    private sealed record CachedSchedule(PrayerLocation Location, PrayerMethod Method, DateOnly Day,
        IReadOnlyList<PrayerTime> Today, PrayerTime TomorrowFirst);
}