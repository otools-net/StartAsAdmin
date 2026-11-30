using NSubstitute;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Tests.Ipc;

public sealed class StartAsAdminServiceClientTests
{
    private readonly IPipeTransport _transport = Substitute.For<IPipeTransport>();
    private readonly StartAsAdminServiceClient _client;

    public StartAsAdminServiceClientTests() => _client = new StartAsAdminServiceClient(_transport);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SaveTask_SendsTaskAndReturnsSavedVersion()
    {
        var task = new ManagedTask { Name = "x", ExecutablePath = "C:\\x.exe" };
        PipeRequest? sent = null;
        _transport.SendAsync(Arg.Do<PipeRequest>(r => sent = r), Arg.Any<CancellationToken>()).Returns(PipeResponse.Ok(task));

        var saved = await _client.SaveTaskAsync(task, Token);

        Assert.Equal(task, saved);
        Assert.Equal(PipeCommand.SaveTask, sent!.Command);
        Assert.Equal(task, sent.GetPayload<ManagedTask>());
    }

    [Fact]
    public async Task SetCredential_ServiceError_ThrowsWithMessage()
    {
        _transport.SendAsync(Arg.Any<PipeRequest>(), Arg.Any<CancellationToken>()).Returns(PipeResponse.Fail("Wrong password"));

        var error = await Assert.ThrowsAsync<PipeCommandException>(() => _client.SetCredentialAsync(".\\Admin", "x", Token));

        Assert.Equal("Wrong password", error.Message);
    }

    [Fact]
    public async Task GetLaunchHistory_SendsRequestedCount()
    {
        PipeRequest? sent = null;
        _transport.SendAsync(Arg.Do<PipeRequest>(r => sent = r), Arg.Any<CancellationToken>())
            .Returns(PipeResponse.Ok(new List<LaunchRecord>()));

        var history = await _client.GetLaunchHistoryAsync(25, Token);

        Assert.Empty(history);
        Assert.Equal(25, sent!.GetPayload<CountPayload>().MaxCount);
    }

    [Fact]
    public async Task DeleteTask_SendsId()
    {
        var id = Guid.NewGuid();
        PipeRequest? sent = null;
        _transport.SendAsync(Arg.Do<PipeRequest>(r => sent = r), Arg.Any<CancellationToken>()).Returns(PipeResponse.Ok());

        await _client.DeleteTaskAsync(id, Token);

        Assert.Equal(id, sent!.GetPayload<TaskIdPayload>().TaskId);
    }

    [Fact]
    public async Task ServiceUnavailable_PropagatesToCaller()
    {
        _transport.SendAsync(Arg.Any<PipeRequest>(), Arg.Any<CancellationToken>())
            .Returns<PipeResponse>(_ => throw new ServiceUnavailableException("not running"));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => _client.GetTasksAsync(Token));
    }
}
