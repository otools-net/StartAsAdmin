using System.IO.Pipes;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Otools.Net.StartAsAdmin.Core.Ipc;

namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>Accepts pipe connections and answers one request per connection.</summary>
/// <param name="pipeName">Name of the pipe.</param>
/// <param name="handleRequest">Handles one request.</param>
/// <param name="logger">Logger.</param>
/// <param name="security">Pipe ACL; defaults to <see cref="PipeSecurityFactory.Create"/>. Tests running as a standard user pass their own.</param>
public sealed partial class NamedPipeServer(
    string pipeName,
    Func<PipeRequest, PipeClientIdentity, CancellationToken, Task<PipeResponse>> handleRequest,
    ILogger<NamedPipeServer> logger,
    PipeSecurity? security = null)
{
    private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(2);

    /// <summary>Upper bound for one conversation (a test run waits up to 60 s for the program to be ready).</summary>
    public static readonly TimeSpan ConversationTimeout = TimeSpan.FromSeconds(90);

    /// <summary>Runs until <paramref name="stoppingToken"/> is cancelled.</summary>
    public async Task RunAsync(CancellationToken stoppingToken)
    {
        var isFirstInstance = true;
        while (!stoppingToken.IsCancellationRequested)
        {
            // FirstPipeInstance on the first server makes creation fail if someone else already owns the name.
            var server = await TryCreateServerAsync(isFirstInstance, stoppingToken).ConfigureAwait(false);
            if (server is null)
            {
                continue;
            }

            isFirstInstance = false;
            try
            {
                await server.WaitForConnectionAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                await server.DisposeAsync().ConfigureAwait(false);
                break;
            }

            _ = ServeAsync(server, stoppingToken);
        }
    }

    private async Task<NamedPipeServerStream?> TryCreateServerAsync(bool firstInstance, CancellationToken stoppingToken)
    {
        try
        {
            return CreateServer(firstInstance);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogCreateFailed(ex, pipeName, firstInstance);
            await WaitBeforeRetryAsync(stoppingToken).ConfigureAwait(false);
            return null;
        }
    }

    private static async Task WaitBeforeRetryAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(_retryDelay, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Stopping: the caller's loop condition ends the server.
        }
    }

    private NamedPipeServerStream CreateServer(bool firstInstance) => NamedPipeServerStreamAcl.Create(
        pipeName,
        PipeDirection.InOut,
        NamedPipeServerStream.MaxAllowedServerInstances,
        PipeTransmissionMode.Byte,
        PipeOptions.Asynchronous | (firstInstance ? PipeOptions.FirstPipeInstance : PipeOptions.None),
        inBufferSize: 0,
        outBufferSize: 0,
        security ?? PipeSecurityFactory.Create());

    private async Task ServeAsync(NamedPipeServerStream server, CancellationToken stoppingToken)
    {
        await using (server.ConfigureAwait(false))
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(ConversationTimeout);
            try
            {
                var request = await PipeProtocol.ReadAsync<PipeRequest>(server, timeout.Token).ConfigureAwait(false);
                var client = PipeClientIdentityResolver.Resolve(server);

                // Defence in depth: the handler and everything it starts (Task.Run included) run as the
                // service's own identity, never as the client (InvalidHandle = the process token).
                var response = await WindowsIdentity.RunImpersonatedAsync(
                    SafeAccessTokenHandle.InvalidHandle,
                    () => handleRequest(request, client, timeout.Token)).ConfigureAwait(false);
                await PipeProtocol.WriteAsync(server, response, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or OperationCanceledException or UnauthorizedAccessException)
            {
                LogConversationFailed(ex);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not create pipe '{PipeName}' (first instance: {FirstInstance}). If this is the first instance, another process may be squatting the name.")]
    private partial void LogCreateFailed(Exception exception, string pipeName, bool firstInstance);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A pipe conversation failed.")]
    private partial void LogConversationFailed(Exception exception);
}
