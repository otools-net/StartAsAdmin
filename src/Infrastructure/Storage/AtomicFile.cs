namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Writes files so that a crash never leaves a half-written file behind.</summary>
internal static class AtomicFile
{
    private const string TempSuffix = ".tmp";

    public static void WriteAllText(string path, string contents) =>
        Write(path, tempPath => File.WriteAllText(tempPath, contents));

    public static void WriteAllBytes(string path, byte[] contents) =>
        Write(path, tempPath => File.WriteAllBytes(tempPath, contents));

    private static void Write(string path, Action<string> writeTemp)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = path + TempSuffix;
        writeTemp(tempPath);
        File.Move(tempPath, path, overwrite: true);
    }
}
