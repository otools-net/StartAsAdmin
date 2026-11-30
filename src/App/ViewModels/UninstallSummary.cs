using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>One-paragraph, user-readable summary of an <see cref="UninstallReport"/>.</summary>
public static class UninstallSummary
{
    public static string Describe(UninstallReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var parts = new List<string> { "The service is removed; managed tasks will not start at logon any more." };
        if (report.ScheduledTasksRemoved > 0)
        {
            parts.Add($"{report.ScheduledTasksRemoved} Task Scheduler task(s) removed.");
        }

        if (report.StartupEntriesRestored > 0)
        {
            parts.Add($"{report.StartupEntriesRestored} original startup entr{(report.StartupEntriesRestored == 1 ? "y" : "ies")} turned back on.");
        }

        if (report.MissingStartupEntries.Count > 0)
        {
            parts.Add($"Not found any more: {string.Join(", ", report.MissingStartupEntries)}.");
        }

        if (report.InstallFolder == InstallFolderRemoval.AfterExit)
        {
            parts.Add("The program folder is deleted when you close StartAsAdmin.");
        }

        parts.Add(report.DataDeleted ? "Task list and saved passwords deleted." : "Task list and saved passwords are kept for a reinstall.");
        return string.Join(" ", parts);
    }
}
