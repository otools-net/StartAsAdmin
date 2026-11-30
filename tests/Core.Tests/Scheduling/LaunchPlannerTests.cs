using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Scheduling;

namespace Otools.Net.StartAsAdmin.Core.Tests.Scheduling;

public sealed class LaunchPlannerTests
{
    private static ManagedTask Task(string name, int delaySeconds = 0, int order = 0) => new()
    {
        Name = name,
        ExecutablePath = "C:\\app.exe",
        Delay = TimeSpan.FromSeconds(delaySeconds),
        Order = order,
    };

    [Fact]
    public void PlanLogon_OrdersByDelayThenOrderThenName()
    {
        var plan = LaunchPlanner.PlanLogon(
        [
            Task("late", 60),
            Task("b", 10, order: 1),
            Task("a", 10, order: 1),
            Task("first", 10, order: 0),
        ]);

        Assert.Equal(["first", "a", "b", "late"], plan.Select(t => t.Name));
    }

    [Fact]
    public void PlanLogon_ExcludesDisabledTasks() =>
        Assert.Empty(LaunchPlanner.PlanLogon([Task("x") with { IsEnabled = false }]));

    [Fact]
    public void PlanLogon_ExcludesTaskSchedulerTasks() =>
        Assert.Empty(LaunchPlanner.PlanLogon([Task("x") with { LaunchMode = LaunchMode.TaskScheduler }]));
}
