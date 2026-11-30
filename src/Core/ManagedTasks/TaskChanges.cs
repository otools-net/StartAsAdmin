using System.Globalization;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.ManagedTasks;

/// <summary>
/// Human-readable difference between two versions of a task, for the audit trail in the event log (always English, like
/// the rest of the log, whatever language the app that made the change uses). Lists
/// what decides what runs and as whom; bookkeeping (order, pins, change stamps) is left out.
/// </summary>
public static class TaskChanges
{
    public static string Describe(ManagedTask? before, ManagedTask after)
    {
        ArgumentNullException.ThrowIfNull(after);
        if (before is null)
        {
            return $"New task: {after.CommandLine} as {Account(after)}{Elevation(after)}, {Mode(after)}"
                + (after.AllowUntrustedLocation ? ", allowed from an unsafe location." : ".");
        }

        var changes = Fields(before, after)
            .Where(field => !string.Equals(field.Before, field.After, StringComparison.Ordinal))
            .Select(field => $"{field.Name}: '{field.Before}' → '{field.After}'")
            .ToList();
        return changes.Count == 0 ? "No changes to what runs." : "Changed " + string.Join("; ", changes) + ".";
    }

    private static IEnumerable<(string Name, string Before, string After)> Fields(ManagedTask before, ManagedTask after)
    {
        yield return ("program", before.ExecutablePath, after.ExecutablePath);
        yield return ("arguments", before.Arguments, after.Arguments);
        yield return ("working folder", before.WorkingDirectory ?? string.Empty, after.WorkingDirectory ?? string.Empty);
        yield return ("account", Account(before), Account(after));
        yield return ("elevated", Text(before.RunElevated), Text(after.RunElevated));
        yield return ("started by", Mode(before), Mode(after));
        yield return ("enabled", Text(before.IsEnabled), Text(after.IsEnabled));
        yield return ("delay", Seconds(before.Delay), Seconds(after.Delay));
        yield return ("allowed from an unsafe location", Text(before.AllowUntrustedLocation), Text(after.AllowUntrustedLocation));
        yield return ("name", before.Name, after.Name);
    }

    private static string Account(ManagedTask task) => task.RunAs switch
    {
        RunAsAccount.CurrentUser => "signed-in user",
        RunAsAccount.LocalSystem => "SYSTEM",
        _ => task.AccountName ?? "(no account)",
    };

    private static string Elevation(ManagedTask task) => task.RunElevated ? " (elevated)" : string.Empty;

    private static string Mode(ManagedTask task) => task.LaunchMode == LaunchMode.Service ? "service" : "Task Scheduler";

    private static string Text(bool value) => value ? "yes" : "no";

    private static string Seconds(TimeSpan delay) => delay.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture) + " s";
}
