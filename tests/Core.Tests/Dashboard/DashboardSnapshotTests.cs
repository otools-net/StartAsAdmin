using System.Globalization;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Tests.Dashboard;

public sealed class DashboardSnapshotTests
{
    private static readonly DateTimeOffset _now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _todayLogon = _now.AddHours(-4);
    private static readonly DateTimeOffset _yesterdayLogon = _now.AddDays(-1);

    [Fact]
    public void Create_Empty_HasNoValues()
    {
        var snapshot = DashboardSnapshot.Create([], [], [], _now);

        Assert.Null(snapshot.LastBoot);
        Assert.Null(snapshot.LastLogon);
        Assert.Null(snapshot.AllAppsReadyAfter);
        Assert.Empty(snapshot.LastLogonBars);
        Assert.Empty(snapshot.BootBars);
    }

    [Fact]
    public void Create_UsesOnlyTheLastLogonForBarsAndReadyTime()
    {
        var launches = new[]
        {
            Launch("Old", _yesterdayLogon, 50),
            Launch("Core Temp", _todayLogon, 12),
            Launch("Backup", _todayLogon, 30),
        };

        var snapshot = DashboardSnapshot.Create(launches, [], [], _now);

        Assert.Equal(_todayLogon, snapshot.LastLogon);
        Assert.Equal(TimeSpan.FromSeconds(30), snapshot.AllAppsReadyAfter);
        Assert.Equal(["Backup", "Core Temp"], snapshot.LastLogonBars.Select(b => b.Label));
        Assert.Equal(1.0, snapshot.LastLogonBars[0].RelativeSize);
        Assert.Equal(0.4, snapshot.LastLogonBars[1].RelativeSize, 3);
    }

    [Fact]
    public void Create_IgnoresTestRunsForLastLogon()
    {
        var testRun = Launch("Manual", _now.AddMinutes(-1), 2) with { Trigger = LaunchTrigger.TestRun };

        var snapshot = DashboardSnapshot.Create([Launch("Core Temp", _todayLogon, 12), testRun], [], [], _now);

        Assert.Equal(_todayLogon, snapshot.LastLogon);
        Assert.Single(snapshot.LastLogonBars);
    }

    [Fact]
    public void Create_CountsFailuresOfTheLastSevenDaysOnly()
    {
        var launches = new[]
        {
            Failed(_todayLogon),
            Failed(_now.AddDays(-6)),
            Failed(_now.AddDays(-8)),
        };

        Assert.Equal(2, DashboardSnapshot.Create(launches, [], [], _now).FailuresInWindow);
    }

    [Fact]
    public void Create_FailedLaunchesAreBarsButNotReadyTime()
    {
        var snapshot = DashboardSnapshot.Create([Launch("ok", _todayLogon, 5), Failed(_todayLogon)], [], [], _now);

        Assert.Equal(TimeSpan.FromSeconds(5), snapshot.AllAppsReadyAfter);
        Assert.Contains(snapshot.LastLogonBars, b => !b.Succeeded && b.Error == "denied");
    }

    [Fact]
    public void Create_LaunchWithoutReadyTime_ShowsItsStartTime()
    {
        // Task Scheduler launches have no ready time: the bar shows when the program was started instead of 0.
        var scheduled = Launch("scheduled", _todayLogon, 0) with { StartedTime = _todayLogon.AddSeconds(30), ReadyTime = null };

        var snapshot = DashboardSnapshot.Create([scheduled], [], [], _now);

        Assert.Equal(TimeSpan.FromSeconds(30), Assert.Single(snapshot.LastLogonBars).Value);
    }

    [Fact]
    public void Create_BootBarsAreOldestFirstAndLastBootIsNewest()
    {
        var boots = new[]
        {
            new BootRecord(_now, TimeSpan.FromSeconds(40), TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(20)),
            new BootRecord(_now.AddDays(-1), TimeSpan.FromSeconds(80), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(50)),
        };

        var snapshot = DashboardSnapshot.Create([], boots, [], _now);

        Assert.Equal(boots[0], snapshot.LastBoot);
        Assert.Equal([1.0, 0.5], snapshot.BootBars.Select(b => b.RelativeSize));
    }

    [Fact]
    public void Create_CountsEnabledTasks()
    {
        var tasks = new[]
        {
            new ManagedTask { Name = "a", ExecutablePath = "C:\\a.exe" },
            new ManagedTask { Name = "b", ExecutablePath = "C:\\b.exe", IsEnabled = false },
        };

        Assert.Equal(1, DashboardSnapshot.Create([], [], tasks, _now).EnabledTaskCount);
    }

    [Theory]
    [InlineData(850, "850 ms")]
    [InlineData(4200, "4.2 s")]
    [InlineData(65000, "1 min 5 s")]
    public void DurationFormatter_FormatsForPeople(int milliseconds, string expected)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        Assert.Equal(expected, DurationFormatter.Format(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void DurationFormatter_Null_IsDash() => Assert.Equal("—", DurationFormatter.Format(null));

    private static LaunchRecord Launch(string name, DateTimeOffset logon, int readySeconds) => new()
    {
        TaskId = Guid.NewGuid(),
        TaskName = name,
        Trigger = LaunchTrigger.Logon,
        LogonTime = logon,
        StartedTime = logon,
        ReadyTime = logon.AddSeconds(readySeconds),
        Succeeded = true,
    };

    private static LaunchRecord Failed(DateTimeOffset logon) => new()
    {
        TaskId = Guid.NewGuid(),
        TaskName = "broken",
        Trigger = LaunchTrigger.Logon,
        LogonTime = logon,
        Succeeded = false,
        ErrorMessage = "denied",
    };
}
