using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Starts a managed task in a user session.</summary>
public interface ITaskLauncher
{
    /// <summary>Starts the task now (the caller handles the delay) and returns its timings.</summary>
    Task<LaunchRecord> LaunchAsync(ManagedTask task, LaunchContext context, CancellationToken cancellationToken);
}
