using System.ServiceProcess;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Options;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;

namespace Otools.Net.StartAsAdmin.Service;

/// <summary>Windows service lifetime that also receives logon/logoff notifications from the SCM.</summary>
internal sealed partial class SessionAwareServiceLifetime : WindowsServiceLifetime
{
    private readonly LogonOrchestrator _orchestrator;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly ILogger<SessionAwareServiceLifetime> _logger;

    public SessionAwareServiceLifetime(
        IHostEnvironment environment,
        IHostApplicationLifetime applicationLifetime,
        ILoggerFactory loggerFactory,
        IOptions<HostOptions> hostOptions,
        IOptions<WindowsServiceLifetimeOptions> serviceOptions,
        LogonOrchestrator orchestrator)
        : base(environment, applicationLifetime, loggerFactory, hostOptions, serviceOptions)
    {
        _orchestrator = orchestrator;
        _applicationLifetime = applicationLifetime;
        _logger = loggerFactory.CreateLogger<SessionAwareServiceLifetime>();
        CanHandleSessionChangeEvent = true;
    }

    protected override void OnSessionChange(SessionChangeDescription changeDescription)
    {
        switch (changeDescription.Reason)
        {
            case SessionChangeReason.SessionLogon:
                _ = ObserveAsync(_orchestrator.OnSessionLogonAsync(changeDescription.SessionId, _applicationLifetime.ApplicationStopping));
                break;
            case SessionChangeReason.SessionLogoff:
                _orchestrator.OnSessionLogoff(changeDescription.SessionId);
                break;
            default:
                break;
        }

        base.OnSessionChange(changeDescription);
    }

    private async Task ObserveAsync(Task logonRun)
    {
        try
        {
            await logonRun.ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogLogonRunFailed(ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Starting the logon tasks failed.")]
    private partial void LogLogonRunFailed(Exception exception);
}
