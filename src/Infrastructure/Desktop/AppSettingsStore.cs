using System.Text.Json;
using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Loads and saves <see cref="AppSettings"/> as JSON. A broken file falls back to defaults.</summary>
public sealed class AppSettingsStore(string filePath)
{
    /// <summary>
    /// Settings file inside the <b>interactive</b> user's profile. The elevated instance runs as the Admin
    /// account, whose LocalAppData is different, so the path is built from the interactive user's profile.
    /// </summary>
    public static string PathForProfile(string profilePath) =>
        Path.Combine(profilePath, "AppData", "Local", ServiceIdentity.VendorFolderName, "StartAsAdmin", "settings.json");

    public AppSettings Load()
    {
        try
        {
            return File.Exists(filePath)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), PipeJson.IndentedOptions) ?? new AppSettings()
                : new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings) =>
        AtomicFile.WriteAllText(filePath, JsonSerializer.Serialize(settings, PipeJson.IndentedOptions));
}
