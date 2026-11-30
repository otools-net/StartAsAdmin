using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Result of a completed uninstall. The service itself is always gone when this is returned.</summary>
public sealed record UninstallReport
{
    public InstallFolderRemoval InstallFolder { get; init; }

    public int ScheduledTasksRemoved { get; init; }

    public int StartupEntriesRestored { get; init; }

    /// <summary>Imported entries that no longer exist (the program was uninstalled or the entry deleted).</summary>
    public IReadOnlyList<string> MissingStartupEntries { get; init; } = [];

    public bool DataDeleted { get; init; }

    /// <summary>Clean-up steps that failed; the rest still ran.</summary>
    public IReadOnlyList<string> Problems { get; init; } = [];
}
