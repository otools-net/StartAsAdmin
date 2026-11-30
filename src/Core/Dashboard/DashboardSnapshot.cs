using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Dashboard;

/// <summary>Numbers shown on the dashboard, computed from launch and boot history.</summary>
public sealed record DashboardSnapshot
{
    /// <summary>How far back failures are counted.</summary>
    public static readonly TimeSpan FailureWindow = TimeSpan.FromDays(7);

    public BootRecord? LastBoot { get; init; }

    /// <summary>Logon time of the most recent logon with launches.</summary>
    public DateTimeOffset? LastLogon { get; init; }

    /// <summary>Time from that logon until the last managed app was ready.</summary>
    public TimeSpan? AllAppsReadyAfter { get; init; }

    public int EnabledTaskCount { get; init; }

    public int FailuresInWindow { get; init; }

    /// <summary>Per-app timings of the last logon, slowest first.</summary>
    public IReadOnlyList<TimingBar> LastLogonBars { get; init; } = [];

    /// <summary>Boot durations, oldest first (for a left-to-right history chart).</summary>
    public IReadOnlyList<TimingBar> BootBars { get; init; } = [];

    public static DashboardSnapshot Create(
        IReadOnlyList<LaunchRecord> launches,
        IReadOnlyList<BootRecord> boots,
        IReadOnlyList<ManagedTask> tasks,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(launches);
        ArgumentNullException.ThrowIfNull(boots);
        ArgumentNullException.ThrowIfNull(tasks);

        var lastLogonLaunches = LaunchesOfLastLogon(launches);
        return new DashboardSnapshot
        {
            LastBoot = boots.MaxBy(b => b.BootTime),
            LastLogon = lastLogonLaunches.FirstOrDefault()?.LogonTime,
            AllAppsReadyAfter = lastLogonLaunches.Where(r => r.Succeeded).Max(r => r.TimeSinceLogon),
            EnabledTaskCount = tasks.Count(t => t.IsEnabled),
            FailuresInWindow = launches.Count(r => !r.Succeeded && r.LogonTime >= now - FailureWindow),
            LastLogonBars = BuildLaunchBars(lastLogonLaunches),
            BootBars = BuildBootBars(boots),
        };
    }

    private static List<LaunchRecord> LaunchesOfLastLogon(IReadOnlyList<LaunchRecord> launches)
    {
        var logonLaunches = launches.Where(r => r.Trigger == LaunchTrigger.Logon).ToList();
        if (logonLaunches.Count == 0)
        {
            return [];
        }

        var lastLogon = logonLaunches.Max(r => r.LogonTime);
        return logonLaunches.Where(r => r.LogonTime == lastLogon).ToList();
    }

    private static List<TimingBar> BuildLaunchBars(List<LaunchRecord> launches)
    {
        var bars = launches
            .Select(r => new { r.TaskName, Value = r.TimeSinceLogon ?? (r.StartedTime - r.LogonTime) ?? TimeSpan.Zero, r.Succeeded, r.ErrorMessage })
            .OrderByDescending(r => r.Value)
            .ToList();
        var max = bars.Count == 0 ? TimeSpan.Zero : bars.Max(b => b.Value);
        return bars.Select(b => new TimingBar(b.TaskName, b.Value, Relative(b.Value, max), b.Succeeded, b.ErrorMessage)).ToList();
    }

    private static List<TimingBar> BuildBootBars(IReadOnlyList<BootRecord> boots)
    {
        var ordered = boots.OrderBy(b => b.BootTime).ToList();
        var max = ordered.Count == 0 ? TimeSpan.Zero : ordered.Max(b => b.TotalDuration);
        return ordered
            .Select(b => new TimingBar(b.BootTime.ToLocalTime().ToString("d MMM", System.Globalization.CultureInfo.CurrentCulture), b.TotalDuration, Relative(b.TotalDuration, max), true, null))
            .ToList();
    }

    private static double Relative(TimeSpan value, TimeSpan max) =>
        max <= TimeSpan.Zero ? 0 : Math.Clamp(value / max, 0, 1);
}
