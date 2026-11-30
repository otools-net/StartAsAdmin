using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.Core.ManagedTasks;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>The task being edited, shared by every step of the task wizard.</summary>
public sealed partial class TaskDraft : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _executablePath = string.Empty;

    [ObservableProperty]
    private string _arguments = string.Empty;

    [ObservableProperty]
    private string _workingDirectory = string.Empty;

    [ObservableProperty]
    private RunAsAccount _runAs = RunAsAccount.SpecificAccount;

    [ObservableProperty]
    private string _accountName = string.Empty;

    [ObservableProperty]
    private bool _runElevated = true;

    [ObservableProperty]
    private LaunchMode _launchMode = LaunchMode.Service;

    [ObservableProperty]
    private double _delaySeconds = ManagedTaskFactory.DefaultDelay.TotalSeconds;

    [ObservableProperty]
    private bool _isEnabled = true;

    [ObservableProperty]
    private bool _allowUntrustedLocation;

    public Guid Id { get; private init; } = Guid.NewGuid();

    public int Order { get; private init; }

    /// <summary>Kept unchanged so editing a task does not forget which startup entry it replaced.</summary>
    public StartupEntry? ImportedFrom { get; private init; }

    public static TaskDraft FromTask(ManagedTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return new TaskDraft
        {
            Id = task.Id,
            Order = task.Order,
            ImportedFrom = task.ImportedFrom,
            Name = task.Name,
            ExecutablePath = task.ExecutablePath,
            Arguments = task.Arguments,
            WorkingDirectory = task.WorkingDirectory ?? string.Empty,
            RunAs = task.RunAs,
            AccountName = task.AccountName ?? string.Empty,
            RunElevated = task.RunElevated,
            LaunchMode = task.LaunchMode,
            DelaySeconds = task.Delay.TotalSeconds,
            IsEnabled = task.IsEnabled,
            AllowUntrustedLocation = task.AllowUntrustedLocation,
        };
    }

    public ManagedTask ToTask() => new()
    {
        Id = Id,
        Order = Order,
        Name = Name.Trim(),
        ExecutablePath = ExecutablePath.Trim().Trim('"'),
        Arguments = Arguments.Trim(),
        WorkingDirectory = string.IsNullOrWhiteSpace(WorkingDirectory) ? null : WorkingDirectory.Trim(),
        RunAs = RunAs,
        AccountName = RunAs == RunAsAccount.SpecificAccount ? AccountName.Trim() : null,
        RunElevated = RunElevated,
        LaunchMode = LaunchMode,
        Delay = TimeSpan.FromSeconds(Math.Round(DelaySeconds)),
        IsEnabled = IsEnabled,
        AllowUntrustedLocation = AllowUntrustedLocation,
        ImportedFrom = ImportedFrom,
    };
}
