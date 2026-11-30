using System.Globalization;
using System.Text.Json;
using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Startup;

/// <summary>Keeps a JSON copy (and the shortcut file) of every deleted startup entry, so deletes can be undone by hand.</summary>
public sealed class StartupEntryBackup(string backupFolder, TimeProvider timeProvider)
{
    /// <summary><c>%LOCALAPPDATA%\Otools.net\StartAsAdmin\Backups</c>.</summary>
    public static string DefaultFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ServiceIdentity.VendorFolderName, "StartAsAdmin", "Backups");

    public string Save(StartupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Directory.CreateDirectory(backupFolder);
        var baseName = $"{timeProvider.GetLocalNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{SafeFileName(entry.Name)}";
        var jsonPath = Path.Combine(backupFolder, baseName + ".json");
        File.WriteAllText(jsonPath, JsonSerializer.Serialize(entry, PipeJson.IndentedOptions));

        if (entry.Source == StartupSourceKind.StartupFolder && entry.FilePath is not null && File.Exists(entry.FilePath))
        {
            File.Copy(entry.FilePath, Path.Combine(backupFolder, baseName + Path.GetExtension(entry.FilePath)), overwrite: true);
        }

        return jsonPath;
    }

    internal static string SafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
    }
}
