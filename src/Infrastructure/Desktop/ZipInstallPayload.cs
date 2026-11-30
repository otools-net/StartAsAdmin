using System.IO.Compression;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>
/// Portable build: the complete folder layout (app, <c>service\</c>, <c>Help\</c>) is a zip embedded in the
/// single exe. It is extracted straight into the target, never into a temporary folder a standard user
/// could change before the elevated copy happens.
/// </summary>
public sealed class ZipInstallPayload(Func<Stream> openZip) : IInstallPayload
{
    public void DeployTo(string targetFolder)
    {
        var target = Path.GetFullPath(targetFolder);
        Directory.CreateDirectory(target);
        var written = ExtractEntries(entry => true, target);
        DirectoryCopier.DeleteFilesNotIn(target, written);
    }

    /// <summary>Extracts the entries under <paramref name="zipFolder"/> (e.g. <c>Help</c>) into <paramref name="targetFolder"/>.</summary>
    public void ExtractFolder(string zipFolder, string targetFolder)
    {
        var prefix = zipFolder.Trim('/', '\\') + "/";
        var target = Path.GetFullPath(targetFolder);
        Directory.CreateDirectory(target);
        ExtractEntries(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase), target, prefix.Length);
    }

    private HashSet<string> ExtractEntries(Func<string, bool> include, string target, int stripPrefixLength = 0)
    {
        var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var stream = openZip();
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        foreach (var entry in zip.Entries)
        {
            var name = entry.FullName.Replace('\\', '/');
            if (name.EndsWith('/') || !include(name))
            {
                continue;
            }

            var destination = ResolveInside(target, name[stripPrefixLength..]);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            entry.ExtractToFile(destination, overwrite: true);
            written.Add(destination);
        }

        return written;
    }

    /// <summary>Rejects entries such as <c>..\..\Windows\x.dll</c> ("zip slip").</summary>
    internal static string ResolveInside(string targetFolder, string relativePath)
    {
        var root = targetFolder.TrimEnd('\\') + '\\';
        var destination = Path.GetFullPath(Path.Combine(root, relativePath.Replace('/', '\\')));
        if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"The package contains an invalid path: {relativePath}");
        }

        return destination;
    }
}
