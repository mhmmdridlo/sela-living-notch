using System.IO;
using System.Text.Json;
using Sela.App.Storage;

namespace Sela.App.Features.Todo;

internal sealed class TodoStore(DirectoryInfo directory)
{
    private const int SchemaVersion = 1;
    private readonly string path = Path.Combine(directory.FullName, "tasks.json");

    internal TodoTask[] Load()
    {
        try
        {
            using var stream = File.OpenRead(path);
            var document = JsonSerializer.Deserialize<TodoDocument>(stream, JsonSerializerOptions.Web);
            if (document is not { SchemaVersion: SchemaVersion, Tasks: { } tasks } ||
                tasks.Any(task => task is null || task.Id == Guid.Empty || string.IsNullOrWhiteSpace(task.Title) ||
                    task.Title.Length > 160 || (task.Date is null && task.Time is not null)) ||
                tasks.Select(task => task.Id).Distinct().Count() != tasks.Length)
            {
                throw new IOException("Format penyimpanan tugas tidak dikenal atau tidak valid.");
            }

            return tasks;
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (JsonException error)
        {
            throw new IOException("File tugas tidak dapat dibaca.", error);
        }
    }

    internal TodoTask[] Change(Func<TodoTask[], TodoTask[]> change)
    {
        // Coordinate read-modify-write across Sela processes. A busy store leaves disk unchanged.
        using var lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var current = Load();
        var updated = change(current);
        if (!current.SequenceEqual(updated))
        {
            AtomicJsonFile.WriteAsync(path, new TodoDocument(SchemaVersion, updated)).GetAwaiter().GetResult();
        }

        return updated;
    }

    private sealed record TodoDocument(int SchemaVersion, TodoTask[] Tasks);
}
