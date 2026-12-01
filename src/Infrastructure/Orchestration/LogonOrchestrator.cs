using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Core.Scheduling;

namespace Otools.Net.StartAsAdmin.Infrastructure.Orchestration;

/// <summary>
/// Reacts to logon/logoff: waits each task's delay (measured from logon), starts it and records the
/// timings. Each session is handled once until it logs off. The user is notified that StartAsAdmin is running
/// and about every program that did not start.
/// </summary>
public sealed partial class LogonOrchestrator(
    IManagedTaskRepository repository,
    TaskLaunchCoordinator coordinator,
    ILaunchHistoryStore history,
    ILogonNotifier notifier,
    TimeProvider timeProvider,
    ILogger<LogonOrchestrator> logger) : IDisposable
{
    private readonly ConcurrentDictionary<int, CancellationTokenSource> _activeSessions = new();

    /// <summary>Starts the logon plan for the session. Returns a task that completes when every launch finished.</summary>
    public Task OnSessionLogonAsync(int sessionId, CancellationToken stoppingToken)
    {
        var sessionCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        if (!_activeSessions.TryAdd(sessionId, sessionCancellation))
        {
            sessionCancellation.Dispose();
            LogAlreadyHandled(sessionId);
            return Task.CompletedTask;
        }

        var context = new LaunchContext(sessionId, timeProvider.GetUtcNow(), LaunchTrigger.Logon);
        return RunPlanAsync(context, sessionCancellation.Token);
    }

    /// <summary>Cancels pending (still delayed) launches of the session.</summary>
    public void OnSessionLogoff(int sessionId)
    {
        if (_activeSessions.TryRemove(sessionId, out var cancellation))
        {
            cancellation.Cancel();
            cancellation.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var sessionId in _activeSessions.Keys)
        {
            OnSessionLogoff(sessionId);
        }
    }

    private async Task RunPlanAsync(LaunchContext context, CancellationToken cancellationToken)
    {
        IReadOnlyList<ManagedTask> plan;
        try
        {
            plan = LaunchPlanner.PlanLogon(repository.GetAll());
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or System.Text.Json.JsonException)
        {
            // A tampered (or unreadable) task list starts nothing; the next service start quarantines it.
            LogTaskListUnusable(ex, context.SessionId);
            notifier.Notify(context.SessionId, LogonNotification.TaskListUnusable());
            return;
        }

        LogPlan(context.SessionId, plan.Count);
        notifier.Notify(context.SessionId, LogonNotification.Started(plan.Count));
        var launches = new List<Task>(plan.Count);
        try
        {
            foreach (var task in plan)
            {
                await DelayUntilAsync(context.LogonTime + task.Delay, cancellationToken).ConfigureAwait(false);
                launches.Add(LaunchAndRecordAsync(task, context, cancellationToken));
            }
        }
        catch (OperationCanceledException)
        {
            LogCancelled(context.SessionId);
        }

        await Task.WhenAll(launches).ConfigureAwait(false);
    }

    private async Task DelayUntilAsync(DateTimeOffset dueTime, CancellationToken cancellationToken)
    {
        var remaining = dueTime - timeProvider.GetUtcNow();
        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining, timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task LaunchAndRecordAsync(ManagedTask task, LaunchContext context, CancellationToken cancellationToken)
    {
        var record = await coordinator.LaunchAsync(task, context, cancellationToken).ConfigureAwait(false);
        history.Add(record);
        if (!record.Succeeded)
        {
            LogLaunchFailed(task.Name, record.ErrorMessage);
            notifier.Notify(context.SessionId, LogonNotification.LaunchFailed(task.Name, record.ErrorMessage));
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Session {SessionId} signed in, but the task list cannot be used; nothing is started.")]
    private partial void LogTaskListUnusable(Exception exception, int sessionId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Session {SessionId} signed in: {TaskCount} task(s) to start.")]
    private partial void LogPlan(int sessionId, int taskCount);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Session {SessionId} was already handled.")]
    private partial void LogAlreadyHandled(int sessionId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Pending launches of session {SessionId} were cancelled.")]
    private partial void LogCancelled(int sessionId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "'{TaskName}' did not start: {Error}")]
    private partial void LogLaunchFailed(string taskName, string? error);
}
