namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>Sends one request to the service and returns its response.</summary>
public interface IPipeTransport
{
    /// <exception cref="ServiceUnavailableException">The service is not running or cannot be trusted.</exception>
    Task<PipeResponse> SendAsync(PipeRequest request, CancellationToken cancellationToken);
}
