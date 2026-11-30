using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Ipc;

public sealed class ServiceCommandHandlerTests
{
    private static readonly PipeClientIdentity _admin = new("PC\\Admin", true, 2);
    private static readonly PipeClientIdentity _standardUser = new("PC\\User", false, 2);

    private readonly IManagedTaskRepository _tasks = Substitute.For<IManagedTaskRepository>();
    private readonly ICredentialVault _vault = Substitute.For<ICredentialVault>();
    private readonly ICredentialVerifier _verifier = Substitute.For<ICredentialVerifier>();
    private readonly IScheduledTaskRegistrar _registrar = Substitute.For<IScheduledTaskRegistrar>();
    private readonly ITaskLauncher _launcher = Substitute.For<ITaskLauncher>();
    private readonly ILaunchHistoryStore _history = Substitute.For<ILaunchHistoryStore>();
    private readonly IExecutableTrustChecker _trust = Substitute.For<IExecutableTrustChecker>();
    private readonly ServiceCommandHandler _handler;

    public ServiceCommandHandlerTests()
    {
        var time = new FakeTimeProvider(TestData.Logon);
        var trust = _trust;
        trust.Check(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(true, []));
        _launcher.LaunchAsync(Arg.Any<ManagedTask>(), Arg.Any<LaunchContext>(), Arg.Any<CancellationToken>())
            .Returns(call => TestData.SuccessRecord(call.Arg<ManagedTask>(), call.Arg<LaunchContext>()));
        _history.Add(Arg.Any<LaunchRecord>()).Returns(call => call.Arg<LaunchRecord>() with { Id = 7 });
        _vault.TryGetPassword(Arg.Any<string>()).Returns("pw");
        _verifier.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns((string?)null);

        var dependencies = new ServiceCommandDependencies(
            _tasks, _vault, _verifier, _registrar,
            new TaskLaunchCoordinator(_launcher, _registrar, trust, time),
            _history, Substitute.For<IBootPerformanceReader>(), trust);
        _handler = new ServiceCommandHandler(
            dependencies, () => new ServiceStatusInfo("1.0", TestData.Logon, 0, "C:\\data"), time, NullLogger<ServiceCommandHandler>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(PipeCommand.SaveTask)]
    [InlineData(PipeCommand.DeleteTask)]
    [InlineData(PipeCommand.SetCredential)]
    [InlineData(PipeCommand.RemoveCredential)]
    [InlineData(PipeCommand.TestRun)]
    public async Task PrivilegedCommand_FromStandardUser_IsDenied(PipeCommand command)
    {
        var response = await _handler.HandleAsync(new PipeRequest(command), _standardUser, Token);

        Assert.False(response.Success);
        Assert.Equal(ServiceCommandHandler.AdminRequiredMessage, response.Error);
        Assert.Empty(_tasks.ReceivedCalls());
        Assert.Empty(_vault.ReceivedCalls());
    }

    [Fact]
    public async Task Reply_FollowsTheLanguageOfTheRequest_AndTheServiceLanguageIsRestored()
    {
        var before = CultureInfo.CurrentUICulture;

        var response = await _handler.HandleAsync(new PipeRequest(PipeCommand.SaveTask) { Language = "es-ES" }, _standardUser, Token);

        Assert.Equal("Esta acción necesita derechos de administrador. Use \"Reiniciar como administrador\" en StartAsAdmin.", response.Error);
        Assert.Equal(before, CultureInfo.CurrentUICulture);
    }

    [Fact]
    public async Task Reply_InAnUnsupportedLanguage_UsesTheServiceLanguage()
    {
        var response = await _handler.HandleAsync(new PipeRequest(PipeCommand.SaveTask) { Language = "de-DE" }, _standardUser, Token);

        Assert.Equal(ServiceCommandHandler.AdminRequiredMessage, response.Error);
        Assert.StartsWith("This action needs administrator rights.", response.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidationErrors_FollowTheLanguageOfTheRequest()
    {
        var invalid = TestData.Task() with { Name = "" };

        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.SaveTask, invalid) with { Language = "ru" }, _admin, Token);

        Assert.Equal("Введите имя задачи.", response.Error);
    }

    [Fact]
    public async Task GetTasks_FromStandardUser_IsAllowed()
    {
        _tasks.GetAll().Returns([TestData.Task()]);

        var response = await _handler.HandleAsync(new PipeRequest(PipeCommand.GetTasks), _standardUser, Token);

        Assert.Single(response.GetPayload<List<ManagedTask>>());
    }

    [Fact]
    public async Task SaveTask_Invalid_ReturnsValidationErrors()
    {
        var invalid = TestData.Task() with { Name = "", ExecutablePath = "relative.exe" };

        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.SaveTask, invalid), _admin, Token);

        Assert.False(response.Success);
        Assert.Contains("name", response.Error, StringComparison.OrdinalIgnoreCase);
        _tasks.DidNotReceiveWithAnyArgs().Save(default!);
    }

    [Fact]
    public async Task SaveTask_WithoutStoredPassword_Fails()
    {
        _vault.TryGetPassword(Arg.Any<string>()).Returns((string?)null);

        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.SaveTask, TestData.Task()), _admin, Token);

        Assert.False(response.Success);
        Assert.Contains("password", response.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveTask_StampsCallerAndTime()
    {
        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.SaveTask, TestData.Task()), _admin, Token);

        var saved = response.GetPayload<ManagedTask>();
        Assert.Equal(@"PC\Admin", saved.LastChangedBy);
        Assert.Equal(TestData.Logon, saved.LastChangedAt);
    }

    [Fact]
    public async Task SaveTask_AllowedFromUnsafeLocation_PinsFilesInTheService()
    {
        FilePin[] pins = [new(@"C:\x\app.exe", "AB")];
        _trust.Pin(Arg.Any<ManagedTask>()).Returns(pins);

        var response = await _handler.HandleAsync(
            PipeRequest.Create(PipeCommand.SaveTask, TestData.Task() with { AllowUntrustedLocation = true }), _admin, Token);

        Assert.Equal(pins, response.GetPayload<ManagedTask>().Pins);
    }

    [Fact]
    public async Task SaveTask_PinsSentByTheApp_AreDropped()
    {
        var forged = TestData.Task() with { Pins = [new(@"C:\x\app.exe", "AB")] };

        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.SaveTask, forged), _admin, Token);

        Assert.Null(response.GetPayload<ManagedTask>().Pins);
        _trust.DidNotReceiveWithAnyArgs().Pin(default!);
    }

    [Fact]
    public async Task SaveTask_TaskSchedulerMode_RegistersScheduledTask()
    {
        var task = TestData.Task(mode: LaunchMode.TaskScheduler);

        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.SaveTask, task), _admin, Token);

        Assert.True(response.Success);
        _registrar.Received(1).Register(Arg.Is<ManagedTask>(t => t.Id == task.Id), "pw");
        _tasks.Received(1).Save(Arg.Is<ManagedTask>(t => t.Id == task.Id));
    }

    [Fact]
    public async Task SaveTask_SwitchingToServiceMode_UnregistersScheduledTask()
    {
        var task = TestData.Task();
        _tasks.Find(task.Id).Returns(task with { LaunchMode = LaunchMode.TaskScheduler });

        await _handler.HandleAsync(PipeRequest.Create(PipeCommand.SaveTask, task), _admin, Token);

        _registrar.Received(1).Unregister(task.Id);
        _registrar.DidNotReceiveWithAnyArgs().Register(default!, default);
    }

    [Fact]
    public async Task DeleteTask_RemovesScheduledTaskToo()
    {
        var id = Guid.NewGuid();
        _tasks.Delete(id).Returns(true);

        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.DeleteTask, new TaskIdPayload(id)), _admin, Token);

        Assert.True(response.Success);
        _registrar.Received(1).Unregister(id);
    }

    [Fact]
    public async Task SetCredential_InvalidPassword_IsNotStored()
    {
        _verifier.Verify(".\\Admin", "bad").Returns("The user name or password is incorrect.");

        var response = await _handler.HandleAsync(
            PipeRequest.Create(PipeCommand.SetCredential, new CredentialPayload(".\\Admin", "bad")), _admin, Token);

        Assert.False(response.Success);
        _vault.DidNotReceiveWithAnyArgs().Save(default!, default!);
    }

    [Fact]
    public async Task SetCredential_Valid_StoresAndReRegistersScheduledTasksOfAccount()
    {
        var scheduled = TestData.Task(mode: LaunchMode.TaskScheduler);
        var other = TestData.Task("Other", mode: LaunchMode.TaskScheduler) with { AccountName = "CONTOSO\\ops" };
        _tasks.GetAll().Returns([scheduled, other, TestData.Task("Service")]);

        var response = await _handler.HandleAsync(
            PipeRequest.Create(PipeCommand.SetCredential, new CredentialPayload("admin", "new")), _admin, Token);

        Assert.True(response.Success);
        _vault.Received(1).Save("admin", "new");
        _registrar.Received(1).Register(scheduled, "new");
        _registrar.DidNotReceive().Register(other, Arg.Any<string?>());
    }

    [Fact]
    public async Task TestRun_LaunchesImmediatelyInCallersSessionAndRecordsIt()
    {
        var task = TestData.Task(delaySeconds: 30);
        _tasks.Find(task.Id).Returns(task);

        var response = await _handler.HandleAsync(PipeRequest.Create(PipeCommand.TestRun, new TaskIdPayload(task.Id)), _admin, Token);

        var record = response.GetPayload<LaunchRecord>();
        Assert.Equal(7, record.Id);
        Assert.Equal(LaunchTrigger.TestRun, record.Trigger);
        await _launcher.Received(1).LaunchAsync(
            Arg.Is<ManagedTask>(t => t.Delay == TimeSpan.Zero),
            Arg.Is<LaunchContext>(c => c.SessionId == _admin.SessionId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingPayload_ReturnsErrorInsteadOfThrowing()
    {
        var response = await _handler.HandleAsync(new PipeRequest(PipeCommand.SaveTask), _admin, Token);

        Assert.False(response.Success);
        Assert.Contains("payload", response.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetStatus_ReturnsStatus()
    {
        var response = await _handler.HandleAsync(new PipeRequest(PipeCommand.GetStatus), _standardUser, Token);

        Assert.Equal("1.0", response.GetPayload<ServiceStatusInfo>().Version);
    }
}
