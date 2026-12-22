using System.IO;

namespace Sela.App.Features.Shelf;

internal sealed class ShelfList(ShelfStore store)
{
    internal IReadOnlyList<string> Paths { get; private set; } = store.Load();

    internal int Add(IEnumerable<string> files)
    {
        var accepted = files.Where(path => Path.IsPathFullyQualified(path) && File.Exists(path))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (accepted.Length > 0)
        {
            Paths = store.Change(paths => paths.Concat(accepted).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
        }

        return accepted.Length;
    }
}
