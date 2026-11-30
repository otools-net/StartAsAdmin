using Microsoft.Win32.TaskScheduler;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Scheduler;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <inheritdoc cref="IUninstallCleanup"/>
public sealed class UninstallCleanup(DataDirectory dataDirectory) : IUninstallCleanup
{
    public IReadOnlyList<ManagedTask> ReadSavedTasks() => new JsonManagedTaskRepository(dataDirectory.TasksFile).GetAll();

    public int RemoveScheduledTasks()
    {
        using var taskService = new TaskService();
        return new ScheduledTaskRegistrar(taskService).RemoveAll();
    }

    public void DeleteData()
    {
        RestrictedFolderDeleter.Delete(dataDirectory.RootPath);
        var parent = Path.GetDirectoryName(Path.GetFullPath(dataDirectory.RootPath).TrimEnd('\\'));
        if (parent is not null && Directory.Exists(parent) && !Directory.EnumerateFileSystemEntries(parent).Any())
        {
            Directory.Delete(parent);
        }
    }
}
