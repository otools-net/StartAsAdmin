using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Tests.Models;

public sealed class ManagedTaskTests
{
    private static readonly ManagedTask _task = new()
    {
        Name = "App",
        ExecutablePath = "C:\\Tools\\My App\\app.exe",
    };

    [Fact]
    public void CommandLine_QuotesExecutable() =>
        Assert.Equal("\"C:\\Tools\\My App\\app.exe\"", _task.CommandLine);

    [Fact]
    public void CommandLine_AppendsArguments() =>
        Assert.Equal("\"C:\\Tools\\My App\\app.exe\" /min", (_task with { Arguments = "/min" }).CommandLine);

    [Fact]
    public void EffectiveWorkingDirectory_DefaultsToExecutableFolder() =>
        Assert.Equal("C:\\Tools\\My App", _task.EffectiveWorkingDirectory);

    [Fact]
    public void EffectiveWorkingDirectory_UsesExplicitValue() =>
        Assert.Equal("D:\\Work", (_task with { WorkingDirectory = "D:\\Work" }).EffectiveWorkingDirectory);

    [Theory]
    [InlineData(RunAsAccount.CurrentUser, null, "Signed-in user")]
    [InlineData(RunAsAccount.LocalSystem, null, "SYSTEM")]
    [InlineData(RunAsAccount.SpecificAccount, ".\\Admin", "Admin")]
    [InlineData(RunAsAccount.SpecificAccount, "CONTOSO\\jane", "CONTOSO\\jane")]
    public void AccountDisplay_DescribesAccount(RunAsAccount runAs, string? account, string expected) =>
        Assert.Equal(expected, (_task with { RunAs = runAs, AccountName = account }).AccountDisplay);

    [Fact]
    public void LaunchRecordFailed_CarriesTaskAndSchedule()
    {
        var logon = new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
        var task = _task with { Delay = TimeSpan.FromSeconds(30) };

        var record = LaunchRecord.Failed(task, new LaunchContext(2, logon, LaunchTrigger.Logon), "boom");

        Assert.False(record.Succeeded);
        Assert.Equal("boom", record.ErrorMessage);
        Assert.Equal(task.Id, record.TaskId);
        Assert.Equal(logon.AddSeconds(30), record.ScheduledTime);
        Assert.Null(record.StartDuration);
    }

    [Fact]
    public void LaunchRecord_ComputesDurations()
    {
        var logon = new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
        var record = new LaunchRecord
        {
            TaskId = Guid.NewGuid(),
            TaskName = "x",
            LogonTime = logon,
            StartedTime = logon.AddSeconds(10),
            ReadyTime = logon.AddSeconds(12),
        };

        Assert.Equal(TimeSpan.FromSeconds(2), record.StartDuration);
        Assert.Equal(TimeSpan.FromSeconds(12), record.TimeSinceLogon);
    }
}
