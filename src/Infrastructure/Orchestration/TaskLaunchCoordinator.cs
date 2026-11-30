using System.Runtime.InteropServices;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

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

        if (task.AllowUntrustedLocation)
        {
            // Allowed from an unsafe location: the files must still be the ones the administrator saw. The
            // check holds them locked (no write/delete sharing) until the process has been created.
            using var pins = trustChecker.VerifyPins(task);
            return pins.BlockReason is { } pinReason
                ? LaunchRecord.Failed(task, context, UiText.Format(InfrastructureStrings.Launch_BlockedPin, pinReason))
                : await StartAsync(task, context, cancellationToken).ConfigureAwait(false);
        }

        var blockReason = GetBlockReason(task);
        return blockReason is not null
            ? LaunchRecord.Failed(task, context, blockReason)
            : await StartAsync(task, context, cancellationToken).ConfigureAwait(false);
    }

    private async Task<LaunchRecord> StartAsync(ManagedTask task, LaunchContext context, CancellationToken cancellationToken) =>
        task.LaunchMode == LaunchMode.Service
            ? await serviceLauncher.LaunchAsync(task, context, cancellationToken).ConfigureAwait(false)
            : RunScheduledTask(task, context);

    private string? GetBlockReason(ManagedTask task)
    {
        var report = trustChecker.Check(task);
        return report.IsTrusted
            ? null
            : UiText.Format(InfrastructureStrings.Launch_BlockedUntrusted, string.Join(" ", report.Issues));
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
