using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 3: started by the StartAsAdmin service or by Task Scheduler.</summary>
public sealed class LaunchModeStepViewModel : WizardStepViewModel
{
    public LaunchModeStepViewModel(TaskDraft draft)
    {
        Draft = draft;
        Draft.PropertyChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsServiceMode));
            OnPropertyChanged(nameof(IsTaskSchedulerMode));
            OnPropertyChanged(nameof(IsTaskSchedulerAvailable));
        };
    }

    public override string Title => "Launch mode";

    public override string Description =>
        "Both modes start the program elevated without a UAC prompt. Pick Service for programs with a window or tray icon.";

    public TaskDraft Draft { get; }

    public bool IsServiceMode
    {
        get => Draft.LaunchMode == LaunchMode.Service;
        set
        {
            if (value)
            {
                Draft.LaunchMode = LaunchMode.Service;
            }
        }
    }

    public bool IsTaskSchedulerMode
    {
        get => Draft.LaunchMode == LaunchMode.TaskScheduler;
        set
        {
            if (value)
            {
                Draft.LaunchMode = LaunchMode.TaskScheduler;
            }
        }
    }

    /// <summary>Task Scheduler cannot run a task as "whoever signs in" with stored credentials.</summary>
    public bool IsTaskSchedulerAvailable => Draft.RunAs != RunAsAccount.CurrentUser;

    public override Task OnEnteredAsync()
    {
        if (!IsTaskSchedulerAvailable)
        {
            IsServiceMode = true;
        }

        return Task.CompletedTask;
    }

    public override Task<bool> ValidateAsync()
    {
        var isPossible = !IsTaskSchedulerMode || IsTaskSchedulerAvailable;
        return Task.FromResult(isPossible || Fail("Task Scheduler mode needs a specific account or SYSTEM. Choose Service mode."));
    }
}
