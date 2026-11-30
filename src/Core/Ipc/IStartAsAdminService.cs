using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>Typed view of the service commands, used by the app's view models.</summary>
public interface IStartAsAdminService
{
    Task<ServiceStatusInfo> GetStatusAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ManagedTask>> GetTasksAsync(CancellationToken cancellationToken = default);

    Task<ManagedTask> SaveTaskAsync(ManagedTask task, CancellationToken cancellationToken = default);

    Task DeleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetCredentialAccountsAsync(CancellationToken cancellationToken = default);

    Task SetCredentialAsync(string accountName, string password, CancellationToken cancellationToken = default);

    Task RemoveCredentialAsync(string accountName, CancellationToken cancellationToken = default);

    Task<LaunchRecord> TestRunAsync(Guid taskId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LaunchRecord>> GetLaunchHistoryAsync(int maxCount, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BootRecord>> GetBootHistoryAsync(int maxCount, CancellationToken cancellationToken = default);

    /// <summary>Checks the program, its arguments and working folder (elevated administrators only).</summary>
    Task<ExecutableTrustReport> CheckTaskAsync(ManagedTask task, CancellationToken cancellationToken = default);
}
