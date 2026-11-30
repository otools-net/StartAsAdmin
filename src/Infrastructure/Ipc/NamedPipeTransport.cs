using System.Globalization;
using System.IO.Pipes;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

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
            // The service answers in the app's language (validation errors, safety-check reasons).
            var localized = request.Language is null ? request with { Language = CultureInfo.CurrentUICulture.Name } : request;
            await PipeProtocol.WriteAsync(pipe, localized, cancellationToken).ConfigureAwait(false);
            return await PipeProtocol.ReadAsync<PipeResponse>(pipe, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException ex)
        {
            throw new ServiceUnavailableException(InfrastructureStrings.Pipe_ConnectionLost, ex);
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
            throw new ServiceUnavailableException(InfrastructureStrings.Pipe_ServiceNotRunning, ex);
        }
    }

    private static void EnsureTrustedServer(NamedPipeClientStream pipe)
    {
        var owner = pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
        if (!PipeSecurityFactory.IsTrustedServerOwner(owner))
        {
            throw new ServiceUnavailableException(
                UiText.Format(InfrastructureStrings.Pipe_UntrustedServer, owner?.Value ?? InfrastructureStrings.Pipe_UnknownAccount));
        }
    }
}
