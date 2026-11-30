using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

/// <summary>Ready-made objects for tests.</summary>
internal static class TestData
{
    public static readonly DateTimeOffset Logon = new(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);

    public static ManagedTask Task(string name = "Core Temp", int delaySeconds = 0, LaunchMode mode = LaunchMode.Service) => new()
    {
        Name = name,
        ExecutablePath = @"C:\Program Files\Core Temp\Core Temp.exe",
        RunAs = RunAsAccount.SpecificAccount,
        AccountName = @".\Admin",
        Delay = TimeSpan.FromSeconds(delaySeconds),
        LaunchMode = mode,
    };

    public static LaunchRecord SuccessRecord(ManagedTask task, LaunchContext context) => new()
    {
        TaskId = task.Id,
        TaskName = task.Name,
        Trigger = context.Trigger,
        SessionId = context.SessionId,
        LogonTime = context.LogonTime,
        ScheduledTime = context.LogonTime + task.Delay,
        StartedTime = context.LogonTime + task.Delay,
        ReadyTime = context.LogonTime + task.Delay + TimeSpan.FromSeconds(1),
        ProcessId = 1234,
        Succeeded = true,
    };
}
