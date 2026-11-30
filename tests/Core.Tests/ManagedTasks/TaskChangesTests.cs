using Otools.Net.StartAsAdmin.Core.ManagedTasks;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Tests.ManagedTasks;

public sealed class TaskChangesTests
{
    private static readonly ManagedTask _task = new()
    {
        Name = "Monitor",
        ExecutablePath = @"C:\Program Files\Monitor\Monitor.exe",
        Arguments = "/min",
        AccountName = @".\Admin",
    };

    [Fact]
    public void NewTask_DescribesTheCommandAndAccount()
    {
        var text = TaskChanges.Describe(null, _task);

        Assert.StartsWith("New task:", text, StringComparison.Ordinal);
        Assert.Contains(@"Monitor.exe"" /min", text, StringComparison.Ordinal);
        Assert.Contains(@".\Admin (elevated)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void NewTaskAllowedFromUnsafeLocation_SaysSo() =>
        Assert.Contains("unsafe location", TaskChanges.Describe(null, _task with { AllowUntrustedLocation = true }), StringComparison.Ordinal);

    [Fact]
    public void ChangedProgramAndArguments_ListsBeforeAndAfter()
    {
        var text = TaskChanges.Describe(_task, _task with { ExecutablePath = @"C:\Windows\System32\cmd.exe", Arguments = @"/c C:\x.bat" });

        Assert.Contains(@"program: 'C:\Program Files\Monitor\Monitor.exe' → 'C:\Windows\System32\cmd.exe'", text, StringComparison.Ordinal);
        Assert.Contains(@"arguments: '/min' → '/c C:\x.bat'", text, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyBookkeepingChanged_ReportsNoChanges() =>
        Assert.Equal("No changes to what runs.", TaskChanges.Describe(_task, _task with { Order = 3, LastChangedBy = "x" }));
}
