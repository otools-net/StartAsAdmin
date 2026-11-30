using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Core.Validation;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;

namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>Executes pipe commands on behalf of the app, enforcing <see cref="PipeCommandPolicy"/>.</summary>
public sealed partial class ServiceCommandHandler(
    ServiceCommandDependencies dependencies,
    Func<ServiceStatusInfo> statusProvider,
    TimeProvider timeProvider,
    ILogger<ServiceCommandHandler> logger)
{
    public const string AdminRequiredMessage =
        "This action needs administrator rights. Use \"Restart as administrator\" in StartAsAdmin.";

    private IManagedTaskRepository Tasks => dependencies.Tasks;

    private ICredentialVault Vault => dependencies.Vault;

    public async Task<PipeResponse> HandleAsync(PipeRequest request, PipeClientIdentity client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(client);
        if (PipeCommandPolicy.RequiresElevatedAdministrator(request.Command) && !client.IsElevatedAdministrator)
        {
            LogDenied(request.Command, client.UserName);
            return PipeResponse.Fail(AdminRequiredMessage);
        }

        try
        {
            return await DispatchAsync(request, client, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            LogCommandFailed(ex, request.Command);
            return PipeResponse.Fail(ex.Message);
        }
    }

    private Task<PipeResponse> DispatchAsync(PipeRequest request, PipeClientIdentity client, CancellationToken cancellationToken) =>
        request.Command == PipeCommand.TestRun
            ? TestRunAsync(request.GetPayload<TaskIdPayload>().TaskId, client, cancellationToken)
            : Task.FromResult(Dispatch(request));

    private PipeResponse Dispatch(PipeRequest request) => request.Command switch
    {
        PipeCommand.GetStatus => PipeResponse.Ok(statusProvider()),
        PipeCommand.GetTasks => PipeResponse.Ok(Tasks.GetAll()),
        PipeCommand.SaveTask => SaveTask(request.GetPayload<ManagedTask>()),
        PipeCommand.DeleteTask => DeleteTask(request.GetPayload<TaskIdPayload>().TaskId),
        PipeCommand.GetCredentialAccounts => PipeResponse.Ok(Vault.GetAccountNames()),
        PipeCommand.SetCredential => SetCredential(request.GetPayload<CredentialPayload>()),
        PipeCommand.RemoveCredential => PipeResponse.Ok(Vault.Remove(request.GetPayload<AccountPayload>().AccountName)),
        PipeCommand.GetLaunchHistory => PipeResponse.Ok(dependencies.History.GetRecent(request.GetPayload<CountPayload>().MaxCount)),
        PipeCommand.GetBootHistory => PipeResponse.Ok(dependencies.BootReader.GetRecentBoots(request.GetPayload<CountPayload>().MaxCount)),
        PipeCommand.CheckExecutable => PipeResponse.Ok(dependencies.TrustChecker.Check(request.GetPayload<ExecutablePayload>().ExecutablePath)),
        _ => PipeResponse.Fail($"Unknown command {request.Command}."),
    };

    private PipeResponse SaveTask(ManagedTask task)
    {
        var errors = ManagedTaskValidator.Validate(task);
        if (errors.Count > 0)
        {
            return PipeResponse.Fail(string.Join(Environment.NewLine, errors));
        }

        var password = GetPasswordIfNeeded(task);
        SyncScheduledTask(task, Tasks.Find(task.Id), password);
        Tasks.Save(task);
        return PipeResponse.Ok(task);
    }

    private string? GetPasswordIfNeeded(ManagedTask task)
    {
        if (task.RunAs != RunAsAccount.SpecificAccount)
        {
            return null;
        }

        return Vault.TryGetPassword(task.AccountName!)
            ?? throw new InvalidOperationException($"No password is stored for '{task.AccountName}'. Add the account first.");
    }

    private void SyncScheduledTask(ManagedTask task, ManagedTask? previous, string? password)
    {
        if (task.LaunchMode == LaunchMode.TaskScheduler)
        {
            dependencies.Registrar.Register(task, password);
        }
        else if (previous?.LaunchMode == LaunchMode.TaskScheduler)
        {
            dependencies.Registrar.Unregister(task.Id);
        }
    }

    private PipeResponse DeleteTask(Guid taskId)
    {
        dependencies.Registrar.Unregister(taskId);
        return Tasks.Delete(taskId) ? PipeResponse.Ok() : PipeResponse.Fail("The task does not exist any more.");
    }

    private PipeResponse SetCredential(CredentialPayload credential)
    {
        var error = dependencies.Verifier.Verify(credential.AccountName, credential.Password);
        if (!string.IsNullOrEmpty(error))
        {
            return PipeResponse.Fail(error);
        }

        Vault.Save(credential.AccountName, credential.Password);
        ReRegisterScheduledTasksOf(credential);
        return PipeResponse.Ok();
    }

    private void ReRegisterScheduledTasksOf(CredentialPayload credential)
    {
        var key = AccountName.Parse(credential.AccountName).ToKey();
        var affected = Tasks.GetAll().Where(t =>
            t.LaunchMode == LaunchMode.TaskScheduler
            && t.RunAs == RunAsAccount.SpecificAccount
            && t.AccountName is not null
            && AccountName.Parse(t.AccountName).ToKey() == key);

        foreach (var task in affected)
        {
            dependencies.Registrar.Register(task, credential.Password);
        }
    }

    private async Task<PipeResponse> TestRunAsync(Guid taskId, PipeClientIdentity client, CancellationToken cancellationToken)
    {
        var task = Tasks.Find(taskId);
        if (task is null)
        {
            return PipeResponse.Fail("The task does not exist any more.");
        }

        var context = new LaunchContext(client.SessionId, timeProvider.GetUtcNow(), LaunchTrigger.TestRun);
        var record = await dependencies.Coordinator.LaunchAsync(task with { Delay = TimeSpan.Zero }, context, cancellationToken).ConfigureAwait(false);
        return PipeResponse.Ok(dependencies.History.Add(record));
    }

    private static bool IsExpected(Exception ex) => ex is InvalidDataException or InvalidOperationException
        or ArgumentException or IOException or UnauthorizedAccessException or COMException or JsonException;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Denied {Command} for non-elevated client {UserName}.")]
    private partial void LogDenied(PipeCommand command, string userName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Command {Command} failed.")]
    private partial void LogCommandFailed(Exception exception, PipeCommand command);
}
