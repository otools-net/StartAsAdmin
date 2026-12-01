using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Extensions.Logging.Abstractions;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Security;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Ipc;

/// <summary>Runs the real pipe server and client in-process on a unique pipe name.</summary>
public sealed class NamedPipeIntegrationTests : IAsyncDisposable
{
    private readonly string _pipeName = $"Otools.Tests.{Guid.NewGuid():N}";
    private readonly CancellationTokenSource _serverStop = new();
    private PipeClientIdentity? _lastClient;
    private Task? _serverTask;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask DisposeAsync()
    {
        await _serverStop.CancelAsync();
        if (_serverTask is not null)
        {
            await _serverTask;
        }

        _serverStop.Dispose();
    }

    [Fact]
    public async Task RoundTrip_DeliversRequestAndResponse()
    {
        StartServer((request, _) => request.Command == PipeCommand.GetStatus
            ? PipeResponse.Ok(new ServiceStatusInfo("9.9", DateTimeOffset.UnixEpoch, 3, "C:\\data"))
            : PipeResponse.Fail("unexpected"));
        var client = new StartAsAdminServiceClient(new NamedPipeTransport(_pipeName, verifyServerOwner: false, TimeSpan.FromSeconds(5)));

        var status = await client.GetStatusAsync(Token);

        Assert.Equal("9.9", status.Version);
        Assert.Equal(3, status.TaskCount);
    }

    [Fact]
    public async Task Server_ResolvesCallerIdentityAndSession()
    {
        StartServer((_, _) => PipeResponse.Ok());
        var transport = new NamedPipeTransport(_pipeName, verifyServerOwner: false, TimeSpan.FromSeconds(5));

        await transport.SendAsync(new PipeRequest(PipeCommand.GetStatus), Token);

        using var me = WindowsIdentity.GetCurrent();
        Assert.NotNull(_lastClient);
        Assert.Equal(me.Name, _lastClient.UserName);
        Assert.Equal(CurrentProcessSecurity.IsElevatedAdministrator(), _lastClient.IsElevatedAdministrator);
        Assert.Equal(System.Diagnostics.Process.GetCurrentProcess().SessionId, _lastClient.SessionId);
    }

    [Fact]
    public async Task Client_RefusesPipeNotOwnedBySystemOrAdministrators()
    {
        Assert.SkipWhen(CurrentProcessSecurity.IsElevatedAdministrator(), "Elevated test runs create admin-owned pipes.");
        StartServer((_, _) => PipeResponse.Ok());
        var transport = new NamedPipeTransport(_pipeName, verifyServerOwner: true, TimeSpan.FromSeconds(5));

        var error = await Assert.ThrowsAsync<ServiceUnavailableException>(() => transport.SendAsync(new PipeRequest(PipeCommand.GetStatus), Token));

        Assert.Contains("refuses to talk to the pipe", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Client_NoServer_ThrowsServiceUnavailable()
    {
        var transport = new NamedPipeTransport(_pipeName, verifyServerOwner: true, TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => transport.SendAsync(new PipeRequest(PipeCommand.GetStatus), Token));
    }

    [Fact]
    public async Task Handler_NeverRunsUnderTheClientsImpersonationToken()
    {
        // Regression: the launcher (Task.Run inside the handler) ran as the pipe client and could not read
        // the SYSTEM-only credential vault. Handlers must run as the service's own identity.
        var server = new NamedPipeServer(
            _pipeName,
            async (_, _, _) =>
            {
                var here = ImpersonationLevelOfCurrentThread();
                var inTaskRun = await Task.Run(ImpersonationLevelOfCurrentThread, CancellationToken.None);
                return PipeResponse.Ok($"{here}|{inTaskRun}");
            },
            NullLogger<NamedPipeServer>.Instance,
            SecurityForCurrentUser());
        _serverTask = server.RunAsync(_serverStop.Token);
        var transport = new NamedPipeTransport(_pipeName, verifyServerOwner: false, TimeSpan.FromSeconds(5));

        for (var i = 0; i < 5; i++)
        {
            var response = await transport.SendAsync(new PipeRequest(PipeCommand.GetStatus), Token);
            Assert.Equal($"{TokenImpersonationLevel.None}|{TokenImpersonationLevel.None}", response.GetPayload<string>());
        }
    }

    private static TokenImpersonationLevel ImpersonationLevelOfCurrentThread()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.ImpersonationLevel;
    }

    [Fact]
    public async Task Server_HandlesSeveralClientsInSequence()
    {
        var calls = 0;
        StartServer((_, _) => PipeResponse.Ok(Interlocked.Increment(ref calls)));
        var transport = new NamedPipeTransport(_pipeName, verifyServerOwner: false, TimeSpan.FromSeconds(5));

        for (var i = 0; i < 3; i++)
        {
            (await transport.SendAsync(new PipeRequest(PipeCommand.GetStatus), Token)).EnsureSuccess();
        }

        Assert.Equal(3, calls);
    }

    /// <summary>Production ACL plus full control for the (standard) user running the tests.</summary>
    private static PipeSecurity SecurityForCurrentUser()
    {
        var security = PipeSecurityFactory.Create();
        using var me = WindowsIdentity.GetCurrent();
        security.AddAccessRule(new PipeAccessRule(me.User!, PipeAccessRights.FullControl, AccessControlType.Allow));
        return security;
    }

    private void StartServer(Func<PipeRequest, PipeClientIdentity, PipeResponse> respond)
    {
        var server = new NamedPipeServer(
            _pipeName,
            (request, client, _) =>
            {
                _lastClient = client;
                return Task.FromResult(respond(request, client));
            },
            NullLogger<NamedPipeServer>.Instance,
            SecurityForCurrentUser());
        _serverTask = server.RunAsync(_serverStop.Token);
    }
}
