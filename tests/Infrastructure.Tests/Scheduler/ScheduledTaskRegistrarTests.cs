using Microsoft.Win32.TaskScheduler;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Scheduler;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Scheduler;

public sealed class ScheduledTaskRegistrarTests
{
    [Fact]
    public void FolderPath_IsInTheOtoolsNetVendorFolder() =>
        Assert.Equal($@"\{Core.ServiceIdentity.VendorFolderName}\StartAsAdmin", ScheduledTaskRegistrar.FolderPath);

    [Fact]
    public void Configure_ElevatedTask_UsesHighestRunLevelAndLogonDelay()
    {
        var task = TestData.Task(delaySeconds: 15, mode: LaunchMode.TaskScheduler) with { Arguments = "/min" };
        using var definition = TaskService.Instance.NewTask();

        ScheduledTaskRegistrar.Configure(definition, task);

        Assert.Equal(TaskRunLevel.Highest, definition.Principal.RunLevel);
        var trigger = Assert.IsType<LogonTrigger>(Assert.Single(definition.Triggers));
        Assert.Equal(TimeSpan.FromSeconds(15), trigger.Delay);
        var action = Assert.IsType<ExecAction>(Assert.Single(definition.Actions));
        Assert.Equal(task.ExecutablePath, action.Path);
        Assert.Equal("/min", action.Arguments);
        Assert.Equal(task.EffectiveWorkingDirectory, action.WorkingDirectory);
        Assert.Equal(TimeSpan.Zero, definition.Settings.ExecutionTimeLimit);
        Assert.False(definition.Settings.DisallowStartIfOnBatteries);
    }

    [Fact]
    public void Configure_NotElevated_UsesLimitedRunLevel()
    {
        using var definition = TaskService.Instance.NewTask();

        ScheduledTaskRegistrar.Configure(definition, TestData.Task() with { RunElevated = false });

        Assert.Equal(TaskRunLevel.LUA, definition.Principal.RunLevel);
    }

    [Fact]
    public void Configure_DisabledTask_DisablesDefinition()
    {
        using var definition = TaskService.Instance.NewTask();

        ScheduledTaskRegistrar.Configure(definition, TestData.Task() with { IsEnabled = false });

        Assert.False(definition.Settings.Enabled);
    }

    [Fact]
    public void Register_SpecificAccountWithoutPassword_Throws()
    {
        var registrar = new ScheduledTaskRegistrar(TaskService.Instance);

        var error = Assert.Throws<InvalidOperationException>(() => registrar.Register(TestData.Task(mode: LaunchMode.TaskScheduler), null));
        Assert.Contains("password", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Register_CurrentUser_Throws()
    {
        var registrar = new ScheduledTaskRegistrar(TaskService.Instance);
        var task = TestData.Task(mode: LaunchMode.TaskScheduler) with { RunAs = RunAsAccount.CurrentUser };

        Assert.Throws<InvalidOperationException>(() => registrar.Register(task, null));
    }

    [Fact]
    public void TaskNameFor_IsStableForTheSameId()
    {
        var id = Guid.NewGuid();

        Assert.Equal(ScheduledTaskRegistrar.TaskNameFor(id), ScheduledTaskRegistrar.TaskNameFor(id));
        Assert.StartsWith("StartAsAdmin-", ScheduledTaskRegistrar.TaskNameFor(id), StringComparison.Ordinal);
    }

    [Fact]
    public void Unregister_MissingTask_DoesNotThrow()
    {
        var registrar = new ScheduledTaskRegistrar(TaskService.Instance);

        var exception = Record.Exception(() => registrar.Unregister(Guid.NewGuid()));

        Assert.Null(exception);
    }
}
