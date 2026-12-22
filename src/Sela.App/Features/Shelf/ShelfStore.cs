using System.IO;
using System.Text.Json;
using Sela.App.Storage;

namespace Sela.App.Features.Shelf;

internal sealed class ShelfStore(DirectoryInfo directory)
{
    private const int Version = 1;
    private readonly string path = Path.Combine(directory.FullName, "shelf.json");

    internal string[] Load()
    {
        try
        {
            using var input = File.OpenRead(path);
            var document = JsonSerializer.Deserialize<ShelfDocument>(input, JsonSerializerOptions.Web);
            if (document is not { SchemaVersion: Version, Paths: { } paths } ||
                paths.Any(path => string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)))
            {
                throw new IOException("Format penyimpanan Shelf tidak valid.");
            }

            return paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (JsonException error)
        {
            throw new IOException("File Shelf tidak dapat dibaca.", error);
        }
    }

    internal string[] Change(Func<string[], string[]> change)
    {
        using var lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var current = Load();
        var next = change(current);
        if (!current.SequenceEqual(next, StringComparer.OrdinalIgnoreCase))
        {
            AtomicJsonFile.WriteAsync(path, new ShelfDocument(Version, next)).GetAwaiter().GetResult();
        }

        return next;
    }

    private sealed record ShelfDocument(int SchemaVersion, string[] Paths);
}
