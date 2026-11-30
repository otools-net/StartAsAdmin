namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Locations of the files the service owns.</summary>
public sealed class DataDirectory(string rootPath)
{
    /// <summary><c>%ProgramData%\Otools\StartAsAdmin</c>.</summary>
    public static DataDirectory Default { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Otools", "StartAsAdmin"));

    public string RootPath { get; } = rootPath;

    public string TasksFile => Path.Combine(RootPath, "tasks.json");

    public string HistoryDatabase => Path.Combine(RootPath, "history.db");

    /// <summary>Sub folder readable by SYSTEM only.</summary>
    public string SecureFolder => Path.Combine(RootPath, "secure");

    public string CredentialsFile => Path.Combine(SecureFolder, "credentials.json");

    public string LogsFolder => Path.Combine(RootPath, "logs");
}
