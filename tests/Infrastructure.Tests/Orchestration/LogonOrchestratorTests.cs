using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Orchestration;

public sealed class LogonOrchestratorTests : IDisposable
{
    private readonly FakeTimeProvider _time = new(TestData.Logon);
    private readonly IManagedTaskRepository _repository = Substitute.For<IManagedTaskRepository>();
    private readonly ILaunchHistoryStore _history = Substitute.For<ILaunchHistoryStore>();
    private const string BrokenPrefix = "Broken ";
    private readonly ILogonNotifier _notifier = Substitute.For<ILogonNotifier>();
    private readonly IExecutableTrustChecker _trust = Substitute.For<IExecutableTrustChecker>();
    private readonly ConcurrentQueue<(string Name, DateTimeOffset At)> _launches = new();
    private readonly LogonOrchestrator _orchestrator;

    public LogonOrchestratorTests()
    {
        var launcher = Substitute.For<ITaskLauncher>();
        launcher.LaunchAsync(Arg.Any<ManagedTask>(), Arg.Any<LaunchContext>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var task = call.Arg<ManagedTask>();
                _launches.Enqueue((task.Name, _time.GetUtcNow()));
                return task.Name.StartsWith(BrokenPrefix, StringComparison.Ordinal)
                    ? LaunchRecord.Failed(task, call.Arg<LaunchContext>(), "Access is denied.")
                    : TestData.SuccessRecord(task, call.Arg<LaunchContext>());
            });

        _trust.Check(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(true, []));
        var coordinator = new TaskLaunchCoordinator(launcher, Substitute.For<IScheduledTaskRegistrar>(), _trust, _time);
        _orchestrator = new LogonOrchestrator(_repository, coordinator, _history, _notifier, _time, NullLogger<LogonOrchestrator>.Instance);
    }

    public void Dispose() => _orchestrator.Dispose();

    [Fact]
    public async Task Logon_NotifiesTheUserThatProgramsAreStarting()
    {
        _repository.GetAll().Returns([TestData.Task("A"), TestData.Task("B"), TestData.Task("Off") with { IsEnabled = false }]);

        await _orchestrator.OnSessionLogonAsync(3, CancellationToken.None);

        _notifier.Received(1).Notify(3, LogonNotification.Started(2));
        _notifier.DidNotReceive().Notify(Arg.Any<int>(), Arg.Is<LogonNotification>(n => n.Kind != LogonNotificationKind.Started));
    }

    [Fact]
    public async Task Logon_NoTasks_StillNotifiesThatStartAsAdminRuns()
    {
        _repository.GetAll().Returns([]);

        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);

        _notifier.Received(1).Notify(1, LogonNotification.Started(0));
    }

    [Fact]
    public async Task Logon_ProgramFailsToStart_NotifiesNameAndReason()
    {
        _repository.GetAll().Returns([TestData.Task("Fine"), TestData.Task(BrokenPrefix + "Monitor")]);

        await _orchestrator.OnSessionLogonAsync(2, CancellationToken.None);

        _notifier.Received(1).Notify(2, LogonNotification.LaunchFailed(BrokenPrefix + "Monitor", "Access is denied."));
        _notifier.DidNotReceive().Notify(Arg.Any<int>(), Arg.Is<LogonNotification>(n => n.TaskName == "Fine"));
    }

    [Fact]
    public async Task Logon_BlockedForSafety_NotifiesTheFailure()
    {
        _trust.Check(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(false, ["Replaceable by a standard user."]));
        _repository.GetAll().Returns([TestData.Task("Unsafe")]);

        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);

        Assert.Empty(_launches);
        _notifier.Received(1).Notify(1, Arg.Is<LogonNotification>(n =>
            n.Kind == LogonNotificationKind.LaunchFailed && n.TaskName == "Unsafe" && n.Error!.Contains("Replaceable", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Logon_TaskListRefused_NotifiesThatNothingStarted()
    {
        _repository.GetAll().Throws(new InvalidDataException("tampered"));

        await _orchestrator.OnSessionLogonAsync(4, CancellationToken.None);

        _notifier.Received(1).Notify(4, LogonNotification.TaskListUnusable());
        _notifier.DidNotReceive().Notify(Arg.Any<int>(), Arg.Is<LogonNotification>(n => n.Kind == LogonNotificationKind.Started));
    }

    [Fact]
    public async Task Logon_TaskListRefused_StartsNothingAndDoesNotThrow()
    {
        _repository.GetAll().Throws(new InvalidDataException("tampered"));

        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);

        Assert.Empty(_launches);
    }

    [Fact]
    public async Task Logon_StartsEachTaskAfterItsDelay()
    {
        _repository.GetAll().Returns([TestData.Task("Late", 30), TestData.Task("Now", 0)]);

        var run = _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);
        _time.Advance(TimeSpan.FromSeconds(29));
        Assert.Equal(["Now"], _launches.Select(l => l.Name));

        _time.Advance(TimeSpan.FromSeconds(1));
        await run;

        Assert.Equal(["Now", "Late"], _launches.Select(l => l.Name));
        Assert.Equal(TestData.Logon.AddSeconds(30), _launches.Last().At);
        _history.Received(2).Add(Arg.Any<LaunchRecord>());
    }

    [Fact]
    public async Task Logon_SkipsDisabledAndTaskSchedulerTasks()
    {
        _repository.GetAll().Returns(
        [
            TestData.Task("Enabled"),
            TestData.Task("Disabled") with { IsEnabled = false },
            TestData.Task("Scheduled", mode: LaunchMode.TaskScheduler),
        ]);

        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);

        Assert.Equal(["Enabled"], _launches.Select(l => l.Name));
    }

    [Fact]
    public async Task Logon_SameSessionTwice_RunsOnlyOnce()
    {
        _repository.GetAll().Returns([TestData.Task()]);

        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);
        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);

        Assert.Single(_launches);
    }

    [Fact]
    public async Task Logoff_CancelsPendingLaunches()
    {
        _repository.GetAll().Returns([TestData.Task("Now", 0), TestData.Task("Later", 60)]);

        var run = _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);
        _orchestrator.OnSessionLogoff(1);
        _time.Advance(TimeSpan.FromMinutes(2));
        await run;

        Assert.Equal(["Now"], _launches.Select(l => l.Name));
    }

    [Fact]
    public async Task Logoff_ThenLogonAgain_RunsAgain()
    {
        _repository.GetAll().Returns([TestData.Task()]);

        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);
        _orchestrator.OnSessionLogoff(1);
        await _orchestrator.OnSessionLogonAsync(1, CancellationToken.None);

        Assert.Equal(2, _launches.Count);
    }
}
