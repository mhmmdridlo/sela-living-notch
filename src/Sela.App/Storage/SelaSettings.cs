using System.Text.Json;

namespace Sela.App.Storage;

internal sealed record SelaSettings(OverlaySettings Overlay, PerformanceSettings Performance,
    PomodoroSettings Pomodoro, PrayerSettings Prayer)
{
    internal const int CurrentSchemaVersion = 1;

    public int SchemaVersion => CurrentSchemaVersion;

    internal static SelaSettings Defaults { get; } = new(
        new(null, 0.5), new(null), new(25, 5), new(null, null, false));

    internal static SelaSettings ReadVersionOne(JsonElement root)
    {
        var overlay = Property(root, "overlay");
        var performance = Property(root, "performance");
        var pomodoro = Property(root, "pomodoro");
        var prayer = Property(root, "prayer");
        var location = ReadLocation(Property(prayer, "location"));
        var methodId = ReadText(prayer, "methodId");

        return new SelaSettings(
            new(ReadText(overlay, "monitorId"),
                ReadNumber(overlay, "horizontalPosition", 0, 1) ?? Defaults.Overlay.HorizontalPosition),
            new(ReadText(performance, "gpuAdapterId")),
            new(ReadMinutes(pomodoro, "focusMinutes", Defaults.Pomodoro.FocusMinutes),
                ReadMinutes(pomodoro, "breakMinutes", Defaults.Pomodoro.BreakMinutes)),
            new(location, methodId,
                location is not null && methodId is not null &&
                Property(prayer, "remindersEnabled").ValueKind == JsonValueKind.True));
    }

    private static PrayerLocation? ReadLocation(JsonElement value)
    {
        var city = ReadText(value, "cityId");
        var latitude = ReadNumber(value, "latitude", -90, 90);
        var longitude = ReadNumber(value, "longitude", -180, 180);
        var zone = ReadText(value, "timeZoneId");

        return city is not null && latitude is double lat && longitude is double lon &&
            zone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _)
            ? new PrayerLocation(city, lat, lon, zone)
            : null;
    }

    private static JsonElement Property(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property)
            ? property : default;

    private static string? ReadText(JsonElement value, string name)
    {
        var property = Property(value, name);
        var text = property.ValueKind == JsonValueKind.String ? property.GetString() : null;
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static double? ReadNumber(JsonElement value, string name, double minimum, double maximum)
    {
        var property = Property(value, name);
        return property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var number) &&
            number >= minimum && number <= maximum ? number : null;
    }

    private static int ReadMinutes(JsonElement value, string name, int fallback)
    {
        var property = Property(value, name);
        return property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var minutes) &&
            PomodoroSettings.IsValidDuration(minutes) ? minutes : fallback;
    }
}

internal sealed record OverlaySettings(string? MonitorId, double HorizontalPosition);
internal sealed record PerformanceSettings(string? GpuAdapterId);
internal sealed record PomodoroSettings(int FocusMinutes, int BreakMinutes)
{
    internal static bool IsValidDuration(int minutes) => minutes is >= 1 and <= 180;
}
internal sealed record PrayerSettings(PrayerLocation? Location, string? MethodId, bool RemindersEnabled);
internal sealed record PrayerLocation(string CityId, double Latitude, double Longitude, string TimeZoneId);
