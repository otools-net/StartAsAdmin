namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Writes files so that a crash never leaves a half-written file behind.</summary>
internal static class AtomicFile
{
    private const string TempSuffix = ".tmp";

    public static void WriteAllText(string path, string contents)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = path + TempSuffix;
        File.WriteAllText(tempPath, contents);
        File.Move(tempPath, path, overwrite: true);
    }
}
