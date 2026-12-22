using Batoulapps.Adhan;
using Batoulapps.Adhan.Internal;
using Sela.App.Storage;

namespace Sela.App.Features.Prayer;

internal sealed record PrayerTime(string Name, DateTimeOffset Utc);

internal static class PrayerCalculator
{
    internal static PrayerTime[] Calculate(PrayerLocation location, PrayerMethod method, DateOnly date)
    {
        var coordinates = new Coordinates(location.Latitude, location.Longitude);
        var parameters = new CalculationParameters(method.FajrAngle, method.IshaAngle) { Madhab = Madhab.SHAFI };
        var times = new PrayerTimes(coordinates, new DateComponents(date.Year, date.Month, date.Day), parameters);
        return
        [
            new("Subuh", AsUtc(times.Fajr)),
            new("Zuhur", AsUtc(times.Dhuhr)),
            new("Asar", AsUtc(times.Asr)),
            new("Magrib", AsUtc(times.Maghrib)),
            new("Isya", AsUtc(times.Isha))
        ];
    }

    private static DateTimeOffset AsUtc(DateTime time) => new(DateTime.SpecifyKind(time, DateTimeKind.Utc));
}
