using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Ipc;

namespace Otools.Net.StartAsAdmin.Service;

/// <summary>Hosts the named pipe the app talks to.</summary>
internal sealed class PipeServerWorker(ServiceCommandHandler handler, ILoggerFactory loggerFactory) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var server = new NamedPipeServer(PipeProtocol.PipeName, handler.HandleAsync, loggerFactory.CreateLogger<NamedPipeServer>());
        return server.RunAsync(stoppingToken);
    }
}
