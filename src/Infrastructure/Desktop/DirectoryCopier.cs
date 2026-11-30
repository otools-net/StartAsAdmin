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
}
