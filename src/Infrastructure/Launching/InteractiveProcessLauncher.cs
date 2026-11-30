using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>
/// Service-mode launcher: starts a task in the user's session with the requested account, elevated,
/// without any UAC dialog. Must run as LocalSystem. Steps are documented in agents/architecture/service-launch.md.
/// </summary>
public sealed partial class InteractiveProcessLauncher(
    ICredentialVault credentialVault,
    IDesktopAccessProvider desktopAccess,
    TimeProvider timeProvider,
    ILogger<InteractiveProcessLauncher> logger) : ITaskLauncher
{
    /// <summary>How long to wait for a program to become ready for input before giving up on the timing.</summary>
    public static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(60);

    private const uint SystemTokenAccess = TOKEN_DUPLICATE | TOKEN_QUERY | TOKEN_ASSIGN_PRIMARY | TOKEN_ADJUST_DEFAULT | TOKEN_ADJUST_SESSIONID;

    public Task<LaunchRecord> LaunchAsync(ManagedTask task, LaunchContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(context);
        return Task.Run(() => Launch(task, context), cancellationToken);
    }

    private LaunchRecord Launch(ManagedTask task, LaunchContext context)
    {
        try
        {
            using var token = CreateSessionToken(task, context.SessionId);
            using var environment = EnvironmentBlock.Create(token);
            var startedAt = timeProvider.GetUtcNow();
            using var process = ProcessStarter.Start(token, task.CommandLine, task.EffectiveWorkingDirectory, environment.Pointer, hidden: false);
            var readyAt = WaitUntilReady(process, startedAt);
            LogStarted(task.Name, process.ProcessId, context.SessionId);
            return CreateSuccessRecord(task, context, process.ProcessId, startedAt, readyAt);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            LogFailed(ex, task.Name);
            return LaunchRecord.Failed(task, context, ex.Message);
        }
    }

    private SafeTokenHandle CreateSessionToken(ManagedTask task, int sessionId)
    {
        using var baseToken = AcquireBaseToken(task, sessionId);
        using var effectiveToken = ApplyElevation(task, baseToken);
        var sessionToken = TokenOperations.Duplicate(effectiveToken);
        try
        {
            TokenOperations.SetSessionId(sessionToken, sessionId);
            if (task.RunAs == RunAsAccount.SpecificAccount)
            {
                UserProfileLoader.Load(sessionToken, AccountName.Parse(task.AccountName!).User);
                desktopAccess.EnsureAccess(sessionId, TokenOperations.GetUserSid(sessionToken));
            }

            return sessionToken;
        }
        catch
        {
            sessionToken.Dispose();
            throw;
        }
    }

    private SafeTokenHandle AcquireBaseToken(ManagedTask task, int sessionId) => task.RunAs switch
    {
        RunAsAccount.CurrentUser => TokenOperations.QuerySessionUserToken(sessionId),
        RunAsAccount.LocalSystem => TokenOperations.OpenCurrentProcessToken(SystemTokenAccess),
        _ => LogonSpecificAccount(task),
    };

    private SafeTokenHandle LogonSpecificAccount(ManagedTask task)
    {
        var accountName = task.AccountName
            ?? throw new InvalidOperationException($"Task '{task.Name}' has no account configured.");
        var password = credentialVault.TryGetPassword(accountName)
            ?? throw new InvalidOperationException(DescribeMissingPassword(accountName));
        return TokenOperations.LogonAccount(AccountName.Parse(accountName), password);
    }

    /// <summary>Error text for a missing password; names the lookup key and the stored accounts (never passwords).</summary>
    private string DescribeMissingPassword(string accountName)
    {
        var stored = credentialVault.GetAccountNames();
        var storedText = stored.Count == 0
            ? UiText.Format(InfrastructureStrings.Launch_NoAccountsStored, credentialVault.DescribeStorage())
            : UiText.Format(InfrastructureStrings.Launch_StoredAccounts, string.Join(", ", stored.Select(a => $"'{a}' ({AccountName.Parse(a).ToKey()})")));
        return UiText.Format(InfrastructureStrings.Launch_NoPassword, accountName, AccountName.Parse(accountName).ToKey(), storedText);
    }

    private static SafeTokenHandle ApplyElevation(ManagedTask task, SafeTokenHandle baseToken)
    {
        if (!task.RunElevated || task.RunAs == RunAsAccount.LocalSystem)
        {
            return TokenOperations.Duplicate(baseToken);
        }

        if (!TokenOperations.CanElevate(baseToken))
        {
            throw new InvalidOperationException(
                UiText.Format(InfrastructureStrings.Launch_NotAdministrator, task.AccountDisplay, task.Name));
        }

        return TokenOperations.GetElevatedToken(baseToken, task.AccountDisplay);
    }

    private DateTimeOffset WaitUntilReady(StartedProcess process, DateTimeOffset startedAt)
    {
        var result = NativeMethods.WaitForInputIdle(process.Handle, (uint)ReadyTimeout.TotalMilliseconds);

        // WAIT_FAILED = console/background program without a message loop: it is "ready" once started.
        return result == WAIT_FAILED ? startedAt : timeProvider.GetUtcNow();
    }

    private static LaunchRecord CreateSuccessRecord(ManagedTask task, LaunchContext context, int processId, DateTimeOffset startedAt, DateTimeOffset readyAt) => new()
    {
        TaskId = task.Id,
        TaskName = task.Name,
        Trigger = context.Trigger,
        SessionId = context.SessionId,
        LogonTime = context.LogonTime,
        ScheduledTime = context.LogonTime + task.Delay,
        StartedTime = startedAt,
        ReadyTime = readyAt,
        ProcessId = processId,
        Succeeded = true,
    };

    [LoggerMessage(Level = LogLevel.Information, Message = "Started '{TaskName}' as process {ProcessId} in session {SessionId}.")]
    private partial void LogStarted(string taskName, int processId, int sessionId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not start '{TaskName}'.")]
    private partial void LogFailed(Exception exception, string taskName);
}
