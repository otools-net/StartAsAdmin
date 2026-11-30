using Otools.Net.StartAsAdmin.Infrastructure.Launching;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Service;

/// <summary>
/// One-time start-up work: enable privileges, secure the data folder, and catch up on a logon that
/// happened before the service was running (fast auto-logon after boot).
/// </summary>
internal sealed partial class ServiceBootstrapper(
    DataFolderGuard dataFolderGuard,
    LogonOrchestrator orchestrator,
    TimeProvider timeProvider,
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

        // Privileges first: the guard needs SeTakeOwnershipPrivilege for objects a user created.
        EnablePrivileges();
        SecureDataFolder();
        CatchUpOnEarlyLogon();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Runs before the pipe server and the orchestrator read anything (hosted services start in order).</summary>
    private void SecureDataFolder()
    {
        var report = dataFolderGuard.Secure(timeProvider.GetUtcNow());
        foreach (var finding in report.Findings)
        {
            LogDataFolderFinding(finding);
        }

        if (report.QuarantinedTasksFile is { } quarantined)
        {
            LogTaskListQuarantined(quarantined);
        }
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Data folder was not secure: {Finding}")]
    private partial void LogDataFolderFinding(string finding);

    [LoggerMessage(Level = LogLevel.Error, Message = "The task list could have been changed by a standard user and was moved to {QuarantinedFile}. No task starts from it. Review it, then re-create the tasks in the app.")]
    private partial void LogTaskListQuarantined(string quarantinedFile);
}
