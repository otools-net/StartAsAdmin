using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Keeps Task Scheduler in sync with managed tasks that use <see cref="LaunchMode.TaskScheduler"/>.</summary>
public interface IScheduledTaskRegistrar
{
    /// <summary>Creates or updates the scheduled task. <paramref name="password"/> is required for named accounts.</summary>
    void Register(ManagedTask task, string? password);

    /// <summary>Removes the scheduled task if it exists.</summary>
    void Unregister(Guid taskId);

    /// <summary>Starts the scheduled task immediately.</summary>
    void RunNow(Guid taskId);
}
