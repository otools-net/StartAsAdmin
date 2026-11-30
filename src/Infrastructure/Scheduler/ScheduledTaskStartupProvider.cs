using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32.TaskScheduler;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using TaskAction = Microsoft.Win32.TaskScheduler.Action;

namespace Otools.Net.StartAsAdmin.Infrastructure.Scheduler;

/// <summary>Scheduled tasks that run at logon or boot (third-party only; Windows' own tasks are skipped).</summary>
public sealed class ScheduledTaskStartupProvider(TaskService taskService) : IStartupSourceProvider
{
    private const string IdPrefix = "task";

    private static readonly string[] _excludedFolders = [@"\Microsoft", ScheduledTaskRegistrar.FolderPath];

    public StartupSourceKind Kind => StartupSourceKind.ScheduledTask;

    public IReadOnlyList<StartupEntry> GetEntries()
    {
        var entries = new List<StartupEntry>();
        CollectFolder(taskService.RootFolder, entries);
        return entries;
    }

    public void SetEnabled(StartupEntry entry, bool enabled)
    {
        using var task = taskService.GetTask(PathOf(entry))
            ?? throw new InvalidOperationException($"Scheduled task '{entry.Name}' no longer exists.");
        task.Enabled = enabled;
    }

    public void Delete(StartupEntry entry)
    {
        using var folder = taskService.GetFolder(entry.Location);
        folder?.DeleteTask(entry.Name, exceptionOnNotExists: false);
    }

    private static void CollectFolder(TaskFolder folder, List<StartupEntry> entries)
    {
        if (IsExcluded(folder.Path))
        {
            return;
        }

        try
        {
            entries.AddRange(folder.Tasks.Where(HasStartupTrigger).Select(CreateEntry));
            foreach (var subFolder in folder.SubFolders)
            {
                CollectFolder(subFolder, entries);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or COMException)
        {
            // Folders the current user may not read are skipped on purpose.
        }
    }

    private static bool IsExcluded(string folderPath) =>
        _excludedFolders.Any(excluded => folderPath.StartsWith(excluded, StringComparison.OrdinalIgnoreCase));

    private static bool HasStartupTrigger(Microsoft.Win32.TaskScheduler.Task task) =>
        task.Definition.Triggers.Any(t => t.TriggerType is TaskTriggerType.Logon or TaskTriggerType.Boot);

    private static StartupEntry CreateEntry(Microsoft.Win32.TaskScheduler.Task task) => new()
    {
        Id = $"{IdPrefix}|{task.Path}",
        Name = task.Name,
        Command = DescribeActions(task.Definition.Actions),
        Source = StartupSourceKind.ScheduledTask,
        Scope = StartupScope.AllUsers,
        Location = task.Folder.Path,
        FilePath = task.Path,
        IsEnabled = task.Enabled,
    };

    private static string DescribeActions(IEnumerable<TaskAction> actions) =>
        string.Join(" & ", actions.Select(action => action is ExecAction exec
            ? $"\"{exec.Path}\" {exec.Arguments}".TrimEnd()
            : action.ToString(CultureInfo.InvariantCulture)));

    private static string PathOf(StartupEntry entry) =>
        entry.FilePath ?? throw new InvalidOperationException($"Entry '{entry.Name}' has no task path.");
}
