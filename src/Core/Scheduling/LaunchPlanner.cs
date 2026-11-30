using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Scheduling;

/// <summary>Decides which tasks the service starts at logon and in which order.</summary>
public static class LaunchPlanner
{
    /// <summary>
    /// Enabled Service-mode tasks ordered by delay, then <see cref="ManagedTask.Order"/>, then name.
    /// Task Scheduler-mode tasks are started by Windows itself and are not part of the plan.
    /// </summary>
    public static IReadOnlyList<ManagedTask> PlanLogon(IEnumerable<ManagedTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        return tasks
            .Where(t => t.IsEnabled && t.LaunchMode == LaunchMode.Service)
            .OrderBy(t => t.Delay)
            .ThenBy(t => t.Order)
            .ThenBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
