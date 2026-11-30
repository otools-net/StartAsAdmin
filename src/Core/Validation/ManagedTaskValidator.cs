using Otools.Net.StartAsAdmin.Core.Models;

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
            errors.Add("Enter a name for the task.");
        }
        else if (task.Name.Length > MaxNameLength)
        {
            errors.Add($"The name can have at most {MaxNameLength} characters.");
        }
    }

    private static void ValidateExecutable(ManagedTask task, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(task.ExecutablePath))
        {
            errors.Add("Choose the program to start.");
        }
        else if (!Path.IsPathFullyQualified(task.ExecutablePath))
        {
            errors.Add("The program path must be a full path, for example C:\\Program Files\\App\\app.exe.");
        }
    }

    private static void ValidateDelay(ManagedTask task, List<string> errors)
    {
        if (task.Delay < TimeSpan.Zero || task.Delay > MaxDelay)
        {
            errors.Add($"The delay must be between 0 seconds and {MaxDelay.TotalMinutes:0} minutes.");
        }
    }

    private static void ValidateAccount(ManagedTask task, List<string> errors)
    {
        if (task.RunAs == RunAsAccount.SpecificAccount && string.IsNullOrWhiteSpace(task.AccountName))
        {
            errors.Add("Enter the account the program runs as, for example .\\Admin.");
        }

        if (task.LaunchMode == LaunchMode.TaskScheduler && task.RunAs == RunAsAccount.CurrentUser)
        {
            errors.Add("Task Scheduler mode needs a specific account or SYSTEM. Use Service mode for the signed-in user.");
        }
    }
}
