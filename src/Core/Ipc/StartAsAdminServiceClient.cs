using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>Maps typed calls to pipe requests. Failed commands throw <see cref="PipeCommandException"/>.</summary>
public sealed class StartAsAdminServiceClient(IPipeTransport transport) : IStartAsAdminService
{
    public Task<ServiceStatusInfo> GetStatusAsync(CancellationToken cancellationToken = default) =>
        QueryAsync<ServiceStatusInfo>(new PipeRequest(PipeCommand.GetStatus), cancellationToken);

    public async Task<IReadOnlyList<ManagedTask>> GetTasksAsync(CancellationToken cancellationToken = default) =>
        await QueryAsync<List<ManagedTask>>(new PipeRequest(PipeCommand.GetTasks), cancellationToken).ConfigureAwait(false);

    public Task<ManagedTask> SaveTaskAsync(ManagedTask task, CancellationToken cancellationToken = default) =>
        QueryAsync<ManagedTask>(PipeRequest.Create(PipeCommand.SaveTask, task), cancellationToken);

    public Task DeleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(PipeRequest.Create(PipeCommand.DeleteTask, new TaskIdPayload(taskId)), cancellationToken);

    public async Task<IReadOnlyList<string>> GetCredentialAccountsAsync(CancellationToken cancellationToken = default) =>
        await QueryAsync<List<string>>(new PipeRequest(PipeCommand.GetCredentialAccounts), cancellationToken).ConfigureAwait(false);

    public Task SetCredentialAsync(string accountName, string password, CancellationToken cancellationToken = default) =>
        ExecuteAsync(PipeRequest.Create(PipeCommand.SetCredential, new CredentialPayload(accountName, password)), cancellationToken);

    public Task RemoveCredentialAsync(string accountName, CancellationToken cancellationToken = default) =>
        ExecuteAsync(PipeRequest.Create(PipeCommand.RemoveCredential, new AccountPayload(accountName)), cancellationToken);

    public Task<LaunchRecord> TestRunAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        QueryAsync<LaunchRecord>(PipeRequest.Create(PipeCommand.TestRun, new TaskIdPayload(taskId)), cancellationToken);

    public async Task<IReadOnlyList<LaunchRecord>> GetLaunchHistoryAsync(int maxCount, CancellationToken cancellationToken = default) =>
        await QueryAsync<List<LaunchRecord>>(PipeRequest.Create(PipeCommand.GetLaunchHistory, new CountPayload(maxCount)), cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<BootRecord>> GetBootHistoryAsync(int maxCount, CancellationToken cancellationToken = default) =>
        await QueryAsync<List<BootRecord>>(PipeRequest.Create(PipeCommand.GetBootHistory, new CountPayload(maxCount)), cancellationToken).ConfigureAwait(false);

    public Task<ExecutableTrustReport> CheckExecutableAsync(string executablePath, CancellationToken cancellationToken = default) =>
        QueryAsync<ExecutableTrustReport>(PipeRequest.Create(PipeCommand.CheckExecutable, new ExecutablePayload(executablePath)), cancellationToken);

    private async Task<T> QueryAsync<T>(PipeRequest request, CancellationToken cancellationToken)
    {
        var response = await transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return response.GetPayload<T>();
    }

    private async Task ExecuteAsync(PipeRequest request, CancellationToken cancellationToken)
    {
        var response = await transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccess();
    }
}
