using System.IO;

namespace Sela.App.Features.Shelf;

internal sealed class ShelfList
{
    internal IReadOnlyList<string> Paths { get; private set; } = [];

    internal static string[] AcceptFiles(IEnumerable<string> files) => files
        .Where(path => Path.IsPathFullyQualified(path) && File.Exists(path))
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    internal void Add(IEnumerable<string> files) =>
        Paths = Paths.Concat(AcceptFiles(files)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
}
