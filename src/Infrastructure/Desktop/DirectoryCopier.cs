namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Recursive folder copy that overwrites existing files.</summary>
public static class DirectoryCopier
{
    public static void Copy(string sourceFolder, string targetFolder)
    {
        Directory.CreateDirectory(targetFolder);
        foreach (var file in Directory.EnumerateFiles(sourceFolder, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceFolder, file);
            var destination = Path.Combine(targetFolder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, overwrite: true);
        }
    }

    /// <summary>
    /// Makes <paramref name="targetFolder"/> an exact copy of <paramref name="sourceFolder"/>: copies every
    /// file and deletes files and folders the source no longer has (DLLs left over from an older version).
    /// </summary>
    public static void Mirror(string sourceFolder, string targetFolder)
    {
        Copy(sourceFolder, targetFolder);
        var expected = Directory.EnumerateFiles(sourceFolder, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetFullPath(Path.Combine(targetFolder, Path.GetRelativePath(sourceFolder, file))));
        DeleteFilesNotIn(targetFolder, expected.ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Deletes every file under <paramref name="folder"/> that is not in <paramref name="keep"/> (full paths), then empty folders.</summary>
    public static void DeleteFilesNotIn(string folder, ISet<string> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);
        var staleFiles = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(file => !keep.Contains(Path.GetFullPath(file)))
            .ToList();
        foreach (var file in staleFiles)
        {
            File.Delete(file);
        }

        // Deepest folders first, so a parent is only checked after its empty children are gone.
        var folders = Directory.EnumerateDirectories(folder, "*", SearchOption.AllDirectories)
            .OrderByDescending(f => f.Length)
            .ToList();
        foreach (var empty in folders.Where(f => !Directory.EnumerateFileSystemEntries(f).Any()))
        {
            Directory.Delete(empty);
        }
    }
}
