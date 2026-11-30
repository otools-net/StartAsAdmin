using System.Globalization;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>One row of the "recent launches" table.</summary>
public sealed record LaunchRow(string TaskName, string When, string Trigger, string StartDuration, string SinceLogon, bool Succeeded, string Status)
{
    public static LaunchRow From(LaunchRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new LaunchRow(
            record.TaskName,
            (record.StartedTime ?? record.ScheduledTime).ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
            record.Trigger == LaunchTrigger.TestRun ? Strings.Launch_TriggerTestRun : Strings.Launch_TriggerLogon,
            DurationFormatter.Format(record.StartDuration),
            DurationFormatter.Format(record.TimeSinceLogon),
            record.Succeeded,
            record.Succeeded ? Strings.Launch_Started : record.ErrorMessage ?? Strings.Launch_Failed);
    }
}
