using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Orchestration;

public sealed class TaskLaunchCoordinatorTests
{
    private static readonly LaunchContext _context = new(2, TestData.Logon, LaunchTrigger.Logon);

    private readonly ITaskLauncher _launcher = Substitute.For<ITaskLauncher>();
    private readonly IScheduledTaskRegistrar _registrar = Substitute.For<IScheduledTaskRegistrar>();
    private readonly IExecutableTrustChecker _trust = Substitute.For<IExecutableTrustChecker>();
    private readonly FakeTimeProvider _time = new(TestData.Logon);
    private readonly TaskLaunchCoordinator _coordinator;

    public TaskLaunchCoordinatorTests()
    {
        _trust.Check(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(true, []));
        _launcher.LaunchAsync(Arg.Any<ManagedTask>(), Arg.Any<LaunchContext>(), Arg.Any<CancellationToken>())
            .Returns(call => TestData.SuccessRecord(call.Arg<ManagedTask>(), call.Arg<LaunchContext>()));
        _coordinator = new TaskLaunchCoordinator(_launcher, _registrar, _trust, _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ServiceMode_UsesInteractiveLauncher()
    {
        var record = await _coordinator.LaunchAsync(TestData.Task(), _context, Token);

        Assert.True(record.Succeeded);
        await _launcher.Received(1).LaunchAsync(Arg.Any<ManagedTask>(), _context, Arg.Any<CancellationToken>());
        _registrar.DidNotReceive().RunNow(Arg.Any<Guid>());
    }

    [Fact]
    public async Task TaskSchedulerMode_RunsScheduledTask()
    {
        var task = TestData.Task(mode: LaunchMode.TaskScheduler);

        var record = await _coordinator.LaunchAsync(task, _context, Token);

        Assert.True(record.Succeeded);
        _registrar.Received(1).RunNow(task.Id);
        await _launcher.DidNotReceive().LaunchAsync(Arg.Any<ManagedTask>(), Arg.Any<LaunchContext>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TaskSchedulerMode_Failure_ReturnsFailedRecord()
    {
        var task = TestData.Task(mode: LaunchMode.TaskScheduler);
        _registrar.When(r => r.RunNow(task.Id)).Throw(new InvalidOperationException("missing"));

        var record = await _coordinator.LaunchAsync(task, _context, Token);

        Assert.False(record.Succeeded);
        Assert.Equal("missing", record.ErrorMessage);
    }

    [Fact]
    public async Task UntrustedExecutable_IsBlocked()
    {
        _trust.Check(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(false, ["Users can modify it."]));

        var record = await _coordinator.LaunchAsync(TestData.Task(), _context, Token);

        Assert.False(record.Succeeded);
        Assert.Contains("Blocked for safety", record.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("Users can modify it.", record.ErrorMessage, StringComparison.Ordinal);
        await _launcher.DidNotReceive().LaunchAsync(Arg.Any<ManagedTask>(), Arg.Any<LaunchContext>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AllowedTask_WithChangedPinnedFile_IsBlocked()
    {
        _trust.VerifyPins(Arg.Any<ManagedTask>()).Returns(PinCheck.Blocked("'C:\\x\\app.exe' changed"));

        var record = await _coordinator.LaunchAsync(TestData.Task() with { AllowUntrustedLocation = true }, _context, Token);

        Assert.False(record.Succeeded);
        Assert.Contains("changed", record.ErrorMessage, StringComparison.Ordinal);
        await _launcher.DidNotReceive().LaunchAsync(Arg.Any<ManagedTask>(), Arg.Any<LaunchContext>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UntrustedExecutable_RunsWhenExplicitlyAllowed()
    {
        _trust.Check(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(false, ["x"]));
        _trust.VerifyPins(Arg.Any<ManagedTask>()).Returns(new PinCheck(null, []));

        var record = await _coordinator.LaunchAsync(TestData.Task() with { AllowUntrustedLocation = true }, _context, Token);

        Assert.True(record.Succeeded);
        _trust.DidNotReceiveWithAnyArgs().Check(default!);
    }
}
