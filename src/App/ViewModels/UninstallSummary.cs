using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>One-paragraph, user-readable summary of an <see cref="UninstallReport"/>.</summary>
public static class UninstallSummary
{
    public static string Describe(UninstallReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var parts = new List<string> { Strings.Uninstall_ServiceRemoved };
        if (report.ScheduledTasksRemoved > 0)
        {
            parts.Add(PluralText.Format(Strings.Uninstall_ScheduledTasksRemoved, report.ScheduledTasksRemoved));
        }

        if (report.StartupEntriesRestored > 0)
        {
            parts.Add(PluralText.Format(Strings.Uninstall_EntriesRestored, report.StartupEntriesRestored));
        }

        if (report.MissingStartupEntries.Count > 0)
        {
            parts.Add(UiText.Format(Strings.Uninstall_NotFound, string.Join(", ", report.MissingStartupEntries)));
        }

        if (report.InstallFolder == InstallFolderRemoval.AfterExit)
        {
            parts.Add(Strings.Uninstall_FolderAfterExit);
        }

        parts.Add(report.DataDeleted ? Strings.Uninstall_DataDeleted : Strings.Uninstall_DataKept);
        return string.Join(" ", parts);
    }
}
