using System.IO;
using System.Text.Json;
using Sela.App.Storage;

namespace Sela.App.Features.Prayer;

internal sealed record PrayerOccurrence(string CityId, DateOnly LocalDate, string Name);

internal sealed class PrayerReminderLedger(DirectoryInfo directory)
{
    private const int Version = 1;
    private readonly string path = Path.Combine(directory.FullName, "prayer-reminders.json");

    internal bool TryClaim(PrayerOccurrence occurrence)
    {
        using var lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var entries = Load();
        if (entries.Contains(occurrence))
        {
            return false;
        }

        var cutoff = occurrence.LocalDate.AddDays(-7);
        var next = entries.Where(entry => entry.LocalDate >= cutoff).Append(occurrence).ToArray();
        AtomicJsonFile.WriteAsync(path, new ReminderDocument(Version, next)).GetAwaiter().GetResult();
        return true;
    }

    private PrayerOccurrence[] Load()
    {
        try
        {
            using var input = File.OpenRead(path);
            var data = JsonSerializer.Deserialize<ReminderDocument>(input, JsonSerializerOptions.Web);
            if (data is not { SchemaVersion: Version, Entries: { } entries } ||
                entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.CityId) ||
                    string.IsNullOrWhiteSpace(entry.Name)))
            {
                throw new IOException("Format penyimpanan pengingat salat tidak valid.");
            }

            return entries;
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (JsonException error)
        {
            throw new IOException("File pengingat salat tidak dapat dibaca.", error);
        }
    }

    private sealed record ReminderDocument(int SchemaVersion, PrayerOccurrence[] Entries);
}
