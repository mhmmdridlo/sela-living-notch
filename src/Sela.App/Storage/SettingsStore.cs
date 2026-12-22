using System.IO;
using System.Text.Json;

namespace Sela.App.Storage;

internal sealed class SettingsStore(DirectoryInfo directory)
{
    private readonly string settingsPath = Path.Combine(directory.FullName, "settings.json");

    internal SettingsStore() : this(LocalDataDirectory.EnsureExists())
    {
    }

    internal SettingsLoadResult Load()
    {
        try
        {
            using var stream = File.OpenRead(settingsPath);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("schemaVersion", out var version) ||
                version.ValueKind != JsonValueKind.Number ||
                !version.TryGetInt32(out var schemaVersion))
            {
                return new(SelaSettings.Defaults, SettingsLoadStatus.InvalidJson);
            }

            return schemaVersion == SelaSettings.CurrentSchemaVersion
                ? new(SelaSettings.ReadVersionOne(root), SettingsLoadStatus.Loaded)
                : new(SelaSettings.Defaults, SettingsLoadStatus.UnsupportedVersion);
        }
        catch (FileNotFoundException)
        {
            return new(SelaSettings.Defaults, SettingsLoadStatus.Missing);
        }
        catch (DirectoryNotFoundException)
        {
            return new(SelaSettings.Defaults, SettingsLoadStatus.Missing);
        }
        catch (JsonException)
        {
            return new(SelaSettings.Defaults, SettingsLoadStatus.InvalidJson);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new(SelaSettings.Defaults, SettingsLoadStatus.Unavailable);
        }
    }

    internal async Task SaveAsync(JsonElement settings, CancellationToken cancellationToken = default)
    {
        if (settings.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Settings must be a JSON object.", nameof(settings));
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (Load().Status is not (SettingsLoadStatus.Loaded or SettingsLoadStatus.Missing))
        {
            throw new IOException("Existing settings could not be read safely and were preserved.");
        }

        await AtomicJsonFile.WriteAsync(settingsPath, settings, cancellationToken).ConfigureAwait(false);
    }
}

internal enum SettingsLoadStatus
{
    Loaded,
    Missing,
    InvalidJson,
    UnsupportedVersion,
    Unavailable
}

internal sealed record SettingsLoadResult(SelaSettings Settings, SettingsLoadStatus Status);
