using Microsoft.Win32.TaskScheduler;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

namespace Otools.Net.StartAsAdmin.Infrastructure.Scheduler;

/// <summary>
/// Registers Task Scheduler-mode managed tasks under <see cref="FolderPath"/>. "Run with highest
/// privileges" plus stored credentials lets Windows start them elevated without a UAC dialog.
/// </summary>
public sealed class ScheduledTaskRegistrar(TaskService taskService) : IScheduledTaskRegistrar
{
    /// <summary>Task Scheduler folder that holds every task created by StartAsAdmin.</summary>
    public const string FolderPath = @"\Otools.net\StartAsAdmin";

    private const string SystemAccount = "SYSTEM";
    private const string Author = "Otools.net StartAsAdmin";

    /// <summary>Name of the scheduled task for a managed task (based on the id so renames keep the link).</summary>
    public static string TaskNameFor(Guid taskId) => $"StartAsAdmin-{taskId:N}";

    public void Register(ManagedTask task, string? password)
    {
        ArgumentNullException.ThrowIfNull(task);
        var (userId, logonType) = ResolvePrincipal(task, password);

        using var definition = taskService.NewTask();
        Configure(definition, task);
        using var folder = EnsureFolder();
        using var registered = folder.RegisterTaskDefinition(
            TaskNameFor(task.Id), definition, TaskCreation.CreateOrUpdate, userId, password, logonType);
    }

    public void Unregister(Guid taskId)
    {
        using var folder = TryGetFolder();
        folder?.DeleteTask(TaskNameFor(taskId), exceptionOnNotExists: false);
    }

    /// <summary>
    /// Deletes every task in <see cref="FolderPath"/>, the folder itself and its <c>\Otools.net</c> parent when
    /// that ends up empty. Used on uninstall: these tasks would otherwise keep starting programs at logon.
    /// </summary>
    /// <returns>Number of tasks deleted.</returns>
    public int RemoveAll()
    {
        using var folder = TryGetFolder();
        if (folder is null)
        {
            return 0;
        }

        var names = folder.Tasks.Select(t => t.Name).ToList();
        foreach (var name in names)
        {
            folder.DeleteTask(name, exceptionOnNotExists: false);
        }

        var parentPath = FolderPath[..FolderPath.LastIndexOf('\\')];
        taskService.RootFolder.DeleteFolder(FolderPath.TrimStart('\\'), exceptionOnNotExists: false);
        DeleteFolderIfEmpty(parentPath);
        return names.Count;
    }

    public void RunNow(Guid taskId)
    {
        using var task = taskService.GetTask($@"{FolderPath}\{TaskNameFor(taskId)}")
            ?? throw new InvalidOperationException(InfrastructureStrings.Scheduler_TaskMissing);
        using var running = task.Run();
    }

    /// <summary>Fills a task definition from a managed task. Public for tests.</summary>
    public static void Configure(TaskDefinition definition, ManagedTask task)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(task);
        definition.RegistrationInfo.Author = Author;
        definition.RegistrationInfo.Description = UiText.Format(InfrastructureStrings.Scheduler_TaskDescription, task.Name);
        definition.Principal.RunLevel = task.RunElevated ? TaskRunLevel.Highest : TaskRunLevel.LUA;
        definition.Settings.Enabled = task.IsEnabled;
        definition.Settings.DisallowStartIfOnBatteries = false;
        definition.Settings.StopIfGoingOnBatteries = false;
        definition.Settings.ExecutionTimeLimit = TimeSpan.Zero;
        definition.Settings.MultipleInstances = TaskInstancesPolicy.IgnoreNew;
        definition.Triggers.Add(new LogonTrigger { Delay = task.Delay });
        definition.Actions.Add(new ExecAction(task.ExecutablePath, NullIfEmpty(task.Arguments), task.EffectiveWorkingDirectory));
    }

    private static (string UserId, TaskLogonType LogonType) ResolvePrincipal(ManagedTask task, string? password) => task.RunAs switch
    {
        RunAsAccount.LocalSystem => (SystemAccount, TaskLogonType.ServiceAccount),
        RunAsAccount.SpecificAccount when !string.IsNullOrEmpty(password) && task.AccountName is not null
            => (task.AccountName, TaskLogonType.Password),
        RunAsAccount.SpecificAccount => throw new InvalidOperationException(
            UiText.Format(InfrastructureStrings.Task_NoPasswordStored, task.AccountName)),
        _ => throw new InvalidOperationException(InfrastructureStrings.Scheduler_NoSignedInUser),
    };

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private TaskFolder EnsureFolder() =>
        TryGetFolder() ?? taskService.RootFolder.CreateFolder(FolderPath.TrimStart('\\'), exceptionOnExists: false);

    private void DeleteFolderIfEmpty(string path)
    {
        TaskFolder? folder;
        try
        {
            folder = taskService.GetFolder(path);
        }
        catch (FileNotFoundException)
        {
            return;
        }

        using (folder)
        {
            if (folder is null || folder.Tasks.Count > 0 || folder.SubFolders.Count > 0)
            {
                return;
            }
        }

        taskService.RootFolder.DeleteFolder(path.TrimStart('\\'), exceptionOnNotExists: false);
    }

    private TaskFolder? TryGetFolder()
    {
        try
        {
            return taskService.GetFolder(FolderPath);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }
}
