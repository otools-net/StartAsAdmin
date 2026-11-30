using System.IO.Pipes;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Core.Ipc;

namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>Client side of the service pipe.</summary>
/// <param name="pipeName">Pipe name; <see cref="PipeProtocol.PipeName"/> in production.</param>
/// <param name="verifyServerOwner">Refuse servers not created by SYSTEM/Administrators (always true in production).</param>
/// <param name="connectTimeout">How long to wait for the service.</param>
public sealed class NamedPipeTransport(string pipeName, bool verifyServerOwner, TimeSpan connectTimeout) : IPipeTransport
{
    public static NamedPipeTransport CreateDefault() => new(PipeProtocol.PipeName, verifyServerOwner: true, TimeSpan.FromSeconds(3));

    public async Task<PipeResponse> SendAsync(PipeRequest request, CancellationToken cancellationToken)
    {
        await using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Impersonation);
        await ConnectAsync(pipe, cancellationToken).ConfigureAwait(false);
        if (verifyServerOwner)
        {
            EnsureTrustedServer(pipe);
        }

        try
        {
            await PipeProtocol.WriteAsync(pipe, request, cancellationToken).ConfigureAwait(false);
            return await PipeProtocol.ReadAsync<PipeResponse>(pipe, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException ex)
        {
            throw new ServiceUnavailableException("The connection to the StartAsAdmin service was lost.", ex);
        }
    }

    private async Task ConnectAsync(NamedPipeClientStream pipe, CancellationToken cancellationToken)
    {
        try
        {
            await pipe.ConnectAsync((int)connectTimeout.TotalMilliseconds, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException ex)
        {
            throw new ServiceUnavailableException("The StartAsAdmin service is not running. Install or start it from Settings.", ex);
        }
    }

    private static void EnsureTrustedServer(NamedPipeClientStream pipe)
    {
        var owner = pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
        if (!PipeSecurityFactory.IsTrustedServerOwner(owner))
        {
            throw new ServiceUnavailableException(
                $"Refusing to talk to the pipe: it was created by {owner?.Value ?? "an unknown account"}, not by the StartAsAdmin service.");
        }
    }
}
