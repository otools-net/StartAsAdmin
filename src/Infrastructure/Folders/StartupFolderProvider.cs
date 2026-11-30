using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Registry;

namespace Otools.Net.StartAsAdmin.Infrastructure.Folders;

/// <summary>Startup entries that are files (usually shortcuts) in a Startup folder.</summary>
public sealed class StartupFolderProvider(
    IReadOnlyList<StartupFolderLocation> locations,
    IShortcutResolver shortcutResolver,
    TimeProvider timeProvider) : IStartupSourceProvider
{
    private const string IdPrefix = "folder";
    private const string ShortcutExtension = ".lnk";
    private static readonly HashSet<string> _ignoredFiles = new(StringComparer.OrdinalIgnoreCase) { "desktop.ini" };

    public StartupSourceKind Kind => StartupSourceKind.StartupFolder;

    public IReadOnlyList<StartupEntry> GetEntries() => locations.SelectMany(ReadLocation).ToList();

    public void SetEnabled(StartupEntry entry, bool enabled)
    {
        var location = FindLocation(entry);
        using var baseKey = location.OpenApprovedBaseKey();
        StartupApprovedStore.SetEnabled(baseKey, location.ApprovedKeyPath, FileNameOf(entry), enabled, timeProvider.GetUtcNow().UtcDateTime);
    }

    public void Delete(StartupEntry entry)
    {
        var location = FindLocation(entry);
        if (entry.FilePath is not null && File.Exists(entry.FilePath))
        {
            File.Delete(entry.FilePath);
        }

        using var baseKey = location.OpenApprovedBaseKey();
        StartupApprovedStore.Remove(baseKey, location.ApprovedKeyPath, FileNameOf(entry));
    }

    private IEnumerable<StartupEntry> ReadLocation(StartupFolderLocation location)
    {
        if (!Directory.Exists(location.FolderPath))
        {
            return [];
        }

        using var baseKey = location.OpenApprovedBaseKey();
        return Directory.EnumerateFiles(location.FolderPath)
            .Where(path => !_ignoredFiles.Contains(Path.GetFileName(path)))
            .Select(path => CreateEntry(location, path, StartupApprovedStore.IsEnabled(baseKey, location.ApprovedKeyPath, Path.GetFileName(path))))
            .ToList();
    }

    private StartupEntry CreateEntry(StartupFolderLocation location, string filePath, bool isEnabled) => new()
    {
        Id = $"{IdPrefix}|{filePath}",
        Name = Path.GetFileNameWithoutExtension(filePath),
        Command = DescribeCommand(filePath),
        Source = StartupSourceKind.StartupFolder,
        Scope = location.Scope,
        Location = location.FolderPath,
        FilePath = filePath,
        IsEnabled = isEnabled,
    };

    private string DescribeCommand(string filePath)
    {
        if (!filePath.EndsWith(ShortcutExtension, StringComparison.OrdinalIgnoreCase))
        {
            return $"\"{filePath}\"";
        }

        return shortcutResolver.TryResolve(filePath) is var (target, arguments)
            ? $"\"{target}\" {arguments}".TrimEnd()
            : $"\"{filePath}\"";
    }

    private static string FileNameOf(StartupEntry entry) =>
        Path.GetFileName(entry.FilePath) ?? throw new InvalidOperationException($"Entry '{entry.Name}' has no file.");

    private StartupFolderLocation FindLocation(StartupEntry entry) =>
        locations.FirstOrDefault(l => string.Equals(l.FolderPath, entry.Location, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"Unknown Startup folder '{entry.Location}'.");
}
