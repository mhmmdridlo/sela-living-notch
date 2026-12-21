using System.IO;

namespace Sela.App.Storage;

internal static class LocalDataDirectory
{
    internal static DirectoryInfo EnsureExists()
    {
        var localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);

        if (!Path.IsPathFullyQualified(localAppData))
        {
            throw new IOException("Windows did not provide a local application data path.");
        }

        return Directory.CreateDirectory(Path.Combine(localAppData, "Sela"));
    }
}
