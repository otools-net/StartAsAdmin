using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Orchestration;

public sealed class LogonOrchestratorTests : IDisposable
{
    private readonly FakeTimeProvider _time = new(TestData.Logon);
    private readonly IManagedTaskRepository _repository = Substitute.For<IManagedTaskRepository>();
    private readonly ILaunchHistoryStore _history = Substitute.For<ILaunchHistoryStore>();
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
                return TestData.SuccessRecord(task, call.Arg<LaunchContext>());
            });

        var trust = Substitute.For<IExecutableTrustChecker>();
        trust.Check(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(true, []));
        var coordinator = new TaskLaunchCoordinator(launcher, Substitute.For<IScheduledTaskRegistrar>(), trust, _time);
        _orchestrator = new LogonOrchestrator(_repository, coordinator, _history, _time, NullLogger<LogonOrchestrator>.Instance);
    }

    public void Dispose() => _orchestrator.Dispose();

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
