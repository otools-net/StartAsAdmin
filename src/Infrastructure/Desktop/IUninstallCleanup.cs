using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>
/// Things the service created while it ran, removed on uninstall by the elevated app (works whether or
/// not the service is still running, because it reads and deletes the files directly).
/// </summary>
public interface IUninstallCleanup
{
    /// <summary>The saved task list (<c>%ProgramData%\Otools.net\StartAsAdmin\tasks.json</c>).</summary>
    IReadOnlyList<ManagedTask> ReadSavedTasks();

    /// <summary>Deletes the Task Scheduler tasks of Task Scheduler-mode tasks. Returns how many.</summary>
    int RemoveScheduledTasks();

    /// <summary>Deletes the task list, launch history, logs and stored passwords.</summary>
    void DeleteData();
}
