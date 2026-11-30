using Otools.Net.StartAsAdmin.Core;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Locations of the files the service owns.</summary>
/// <param name="rootPath">The data folder.</param>
/// <param name="vendorFolder">
/// The parent folder the guard also locks down (<c>%ProgramData%\Otools.net</c>), or null for a custom
/// data folder whose parent is not ours to change.
/// </param>
public sealed class DataDirectory(string rootPath, string? vendorFolder = null)
{
    /// <summary>Prefix of a task list moved aside because it could have been forged.</summary>
    public const string QuarantinePrefix = "tasks.json.quarantined-";

    private static readonly string _defaultVendorFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), ServiceIdentity.VendorFolderName);

    /// <summary><c>%ProgramData%\Otools.net\StartAsAdmin</c>.</summary>
    public static DataDirectory Default { get; } = new(Path.Combine(_defaultVendorFolder, "StartAsAdmin"), _defaultVendorFolder);

    public string RootPath { get; } = rootPath;

    public string? VendorFolder { get; } = vendorFolder;

    public string TasksFile => Path.Combine(RootPath, "tasks.json");

    public string HistoryDatabase => Path.Combine(RootPath, "history.db");

    /// <summary>Sub folder readable by SYSTEM only.</summary>
    public string SecureFolder => Path.Combine(RootPath, "secure");

    public string CredentialsFile => Path.Combine(SecureFolder, "credentials.json");

    /// <summary>SHA-256 of <see cref="TasksFile"/> (see <see cref="TaskListSeal"/>); SYSTEM-only like the credentials.</summary>
    public string TaskSealFile => Path.Combine(SecureFolder, "tasks.seal");

    public string LogsFolder => Path.Combine(RootPath, "logs");

    /// <summary>Task lists the guard quarantined that an administrator has not reviewed yet.</summary>
    public IReadOnlyList<string> FindQuarantinedTaskLists() =>
        Directory.Exists(RootPath)
            ? Directory.GetFiles(RootPath, QuarantinePrefix + "*").Order(StringComparer.OrdinalIgnoreCase).ToList()
            : [];
}
