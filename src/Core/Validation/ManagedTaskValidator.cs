using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Resources;

namespace Otools.Net.StartAsAdmin.Core.Validation;

/// <summary>Business rules for a <see cref="ManagedTask"/>. Used by the wizard and again by the service.</summary>
public static class ManagedTaskValidator
{
    /// <summary>Longest delay allowed after logon.</summary>
    public static readonly TimeSpan MaxDelay = TimeSpan.FromHours(1);

    public const int MaxNameLength = 100;

    /// <summary>Returns the list of problems; empty when the task is valid.</summary>
    public static IReadOnlyList<string> Validate(ManagedTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        var errors = new List<string>();
        ValidateName(task, errors);
        ValidateExecutable(task, errors);
        ValidateDelay(task, errors);
        ValidateAccount(task, errors);
        return errors;
    }

    private static void ValidateName(ManagedTask task, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(task.Name))
        {
            errors.Add(CoreStrings.Validation_NameMissing);
        }
        else if (task.Name.Length > MaxNameLength)
        {
            errors.Add(UiText.Format(CoreStrings.Validation_NameTooLong, MaxNameLength));
        }
    }

    private static void ValidateExecutable(ManagedTask task, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(task.ExecutablePath))
        {
            errors.Add(CoreStrings.Validation_ProgramMissing);
        }
        else if (!Path.IsPathFullyQualified(task.ExecutablePath))
        {
            errors.Add(CoreStrings.Validation_ProgramNotFullPath);
        }
    }

    private static void ValidateDelay(ManagedTask task, List<string> errors)
    {
        if (task.Delay < TimeSpan.Zero || task.Delay > MaxDelay)
        {
            errors.Add(UiText.Format(CoreStrings.Validation_DelayOutOfRange, MaxDelay.TotalMinutes));
        }
    }

    private static void ValidateAccount(ManagedTask task, List<string> errors)
    {
        if (task.RunAs == RunAsAccount.SpecificAccount && string.IsNullOrWhiteSpace(task.AccountName))
        {
            errors.Add(CoreStrings.Validation_AccountMissing);
        }

        if (task.LaunchMode == LaunchMode.TaskScheduler && task.RunAs == RunAsAccount.CurrentUser)
        {
            errors.Add(CoreStrings.Validation_SchedulerNeedsAccount);
        }
    }
}
