using System.Runtime.InteropServices;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Orchestration;

/// <summary>Applies the safety check and starts a task with the launcher that matches its mode.</summary>
public sealed class TaskLaunchCoordinator(
    ITaskLauncher serviceLauncher,
    IScheduledTaskRegistrar scheduledTaskRegistrar,
    IExecutableTrustChecker trustChecker,
    TimeProvider timeProvider)
{
    public async Task<LaunchRecord> LaunchAsync(ManagedTask task, LaunchContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(context);

        var blockReason = GetBlockReason(task);
        if (blockReason is not null)
        {
            return LaunchRecord.Failed(task, context, blockReason);
        }

        return task.LaunchMode == LaunchMode.Service
            ? await serviceLauncher.LaunchAsync(task, context, cancellationToken).ConfigureAwait(false)
            : RunScheduledTask(task, context);
    }

    private string? GetBlockReason(ManagedTask task)
    {
        if (task.AllowUntrustedLocation)
        {
            return null;
        }

        var report = trustChecker.Check(task.ExecutablePath);
        return report.IsTrusted
            ? null
            : "Blocked for safety: a standard user could replace this program. " + string.Join(" ", report.Issues);
    }

    private LaunchRecord RunScheduledTask(ManagedTask task, LaunchContext context)
    {
        try
        {
            scheduledTaskRegistrar.RunNow(task.Id);
            var now = timeProvider.GetUtcNow();
            return new LaunchRecord
            {
                TaskId = task.Id,
                TaskName = task.Name,
                Trigger = context.Trigger,
                SessionId = context.SessionId,
                LogonTime = context.LogonTime,
                ScheduledTime = context.LogonTime + task.Delay,
                StartedTime = now,
                ReadyTime = now,
                Succeeded = true,
            };
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException or UnauthorizedAccessException)
        {
            return LaunchRecord.Failed(task, context, ex.Message);
        }
    }
}
