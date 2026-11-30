using Otools.Net.StartAsAdmin.Infrastructure.Launching;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Service;

/// <summary>
/// One-time start-up work: secure the data folder, enable privileges, and catch up on a logon that
/// happened before the service was running (fast auto-logon after boot).
/// </summary>
internal sealed partial class ServiceBootstrapper(
    DataDirectory dataDirectory,
    LogonOrchestrator orchestrator,
    IHostApplicationLifetime applicationLifetime,
    ILogger<ServiceBootstrapper> logger) : IHostedService
{
    /// <summary>If the machine booted less than this long ago, a signed-in console user is treated as a fresh logon.</summary>
    public static readonly TimeSpan CatchUpWindow = TimeSpan.FromMinutes(5);

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!CurrentProcessSecurity.IsLocalSystem())
        {
            LogNotSystem();
            return Task.CompletedTask;
        }

        SecureDataFolder();
        EnablePrivileges();
        CatchUpOnEarlyLogon();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void SecureDataFolder()
    {
        SecureDirectory.EnsureRestricted(dataDirectory.RootPath, allowAdministrators: true);
        SecureDirectory.EnsureRestricted(dataDirectory.SecureFolder, allowAdministrators: false);
    }

    private void EnablePrivileges()
    {
        var failed = ServicePrivileges.EnableRequired();
        if (failed.Count > 0)
        {
            LogPrivilegesMissing(string.Join(", ", failed));
        }
    }

    private void CatchUpOnEarlyLogon()
    {
        var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
        if (uptime < CatchUpWindow && InteractiveSessions.TryGetSignedInConsoleSession(out var sessionId))
        {
            LogCatchUp(sessionId);
            _ = orchestrator.OnSessionLogonAsync(sessionId, applicationLifetime.ApplicationStopping);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Not running as LocalSystem: tasks cannot be started. Install the service from the app.")]
    private partial void LogNotSystem();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not enable privileges: {Privileges}.")]
    private partial void LogPrivilegesMissing(string privileges);

    [LoggerMessage(Level = LogLevel.Information, Message = "User already signed in to session {SessionId} shortly after boot; starting logon tasks.")]
    private partial void LogCatchUp(int sessionId);
}
