using Sela.App.Storage;

namespace Sela.App.Features.Prayer;

internal sealed record PrayerCity(string Label, PrayerLocation Location)
{
    public string Id => Location.CityId;
}

internal sealed record PrayerMethod(string Id, string Label, double FajrAngle, double IshaAngle);

internal static class PrayerCatalog
{
    internal static IReadOnlyList<PrayerCity> Cities { get; } =
    [
        new("Jakarta (WIB)", new("jakarta", -6.21462, 106.84513, "SE Asia Standard Time")),
        new("Makassar (WITA)", new("makassar", -5.14861, 119.43194, "Singapore Standard Time")),
        new("Jayapura (WIT)", new("jayapura", -2.53371, 140.71813, "Tokyo Standard Time"))
    ];

    internal static IReadOnlyList<PrayerMethod> Methods { get; } =
    [
        new("kemenag", "Kemenag · 20°/18°", 20, 18),
        new("mwl", "Muslim World League · 18°/17°", 18, 17)
    ];

    internal static PrayerMethod? FindMethod(string? id) => Methods.FirstOrDefault(method => method.Id == id);
}
