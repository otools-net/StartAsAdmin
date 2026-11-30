using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.ManagedTasks;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Core.Validation;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>Executes pipe commands on behalf of the app, enforcing <see cref="PipeCommandPolicy"/>.</summary>
public sealed partial class ServiceCommandHandler(
    ServiceCommandDependencies dependencies,
    Func<ServiceStatusInfo> statusProvider,
    TimeProvider timeProvider,
    ILogger<ServiceCommandHandler> logger)
{
    public static string AdminRequiredMessage => InfrastructureStrings.Pipe_AdminRequired;

    private IManagedTaskRepository Tasks => dependencies.Tasks;

    private ICredentialVault Vault => dependencies.Vault;

    public async Task<PipeResponse> HandleAsync(PipeRequest request, PipeClientIdentity client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(client);

        // Messages for the app follow its UI language; log and event-log text is English either way.
        var serviceLanguage = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = UiLanguages.Find(request.Language) ?? serviceLanguage;
        try
        {
            return await HandleInLanguageAsync(request, client, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            CultureInfo.CurrentUICulture = serviceLanguage;
        }
    }

    private async Task<PipeResponse> HandleInLanguageAsync(PipeRequest request, PipeClientIdentity client, CancellationToken cancellationToken)
    {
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
            : Task.FromResult(Dispatch(request, client));

    private PipeResponse Dispatch(PipeRequest request, PipeClientIdentity client) => request.Command switch
    {
        PipeCommand.GetStatus => PipeResponse.Ok(statusProvider()),
        PipeCommand.GetTasks => PipeResponse.Ok(Tasks.GetAll()),
        PipeCommand.SaveTask => SaveTask(request.GetPayload<ManagedTask>(), client),
        PipeCommand.DeleteTask => DeleteTask(request.GetPayload<TaskIdPayload>().TaskId, client),
        PipeCommand.GetCredentialAccounts => PipeResponse.Ok(Vault.GetAccountNames()),
        PipeCommand.SetCredential => SetCredential(request.GetPayload<CredentialPayload>()),
        PipeCommand.RemoveCredential => PipeResponse.Ok(Vault.Remove(request.GetPayload<AccountPayload>().AccountName)),
        PipeCommand.GetLaunchHistory => PipeResponse.Ok(dependencies.History.GetRecent(request.GetPayload<CountPayload>().MaxCount)),
        PipeCommand.GetBootHistory => PipeResponse.Ok(dependencies.BootReader.GetRecentBoots(request.GetPayload<CountPayload>().MaxCount)),
        PipeCommand.CheckTask => PipeResponse.Ok(dependencies.TrustChecker.Check(request.GetPayload<ManagedTask>())),
        _ => PipeResponse.Fail($"Unknown command {request.Command}."),
    };

    private PipeResponse SaveTask(ManagedTask task, PipeClientIdentity client)
    {
        var errors = ManagedTaskValidator.Validate(task);
        if (errors.Count > 0)
        {
            return PipeResponse.Fail(string.Join(Environment.NewLine, errors));
        }

        var password = GetPasswordIfNeeded(task);
        var previous = Tasks.Find(task.Id);
        var stamped = task with
        {
            // Pins come from the service only: what the files contain right now, as SYSTEM sees them.
            Pins = task.AllowUntrustedLocation ? dependencies.TrustChecker.Pin(task) : null,
            LastChangedBy = client.UserName,
            LastChangedAt = timeProvider.GetUtcNow(),
        };
        SyncScheduledTask(stamped, previous, password);
        Tasks.Save(stamped);
        LogTaskSaved(stamped.Name, client.UserName, TaskChanges.Describe(previous, stamped));
        return PipeResponse.Ok(stamped);
    }

    private string? GetPasswordIfNeeded(ManagedTask task)
    {
        if (task.RunAs != RunAsAccount.SpecificAccount)
        {
            return null;
        }

        return Vault.TryGetPassword(task.AccountName!)
            ?? throw new InvalidOperationException(UiText.Format(InfrastructureStrings.Task_NoPasswordStored, task.AccountName));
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

    private PipeResponse DeleteTask(Guid taskId, PipeClientIdentity client)
    {
        var previous = Tasks.Find(taskId);
        dependencies.Registrar.Unregister(taskId);
        if (!Tasks.Delete(taskId))
        {
            return PipeResponse.Fail(InfrastructureStrings.Task_NotFound);
        }

        LogTaskDeleted(previous?.Name ?? taskId.ToString(), client.UserName, previous?.CommandLine ?? string.Empty);
        return PipeResponse.Ok();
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
            return PipeResponse.Fail(InfrastructureStrings.Task_NotFound);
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

    // Audit trail in the Application event log (source Otools.net.StartAsAdmin): who changed which task, and how.
    // Warning level because the event log provider drops Information entries by default.
    [LoggerMessage(EventId = 2001, Level = LogLevel.Warning, Message = "Task '{TaskName}' saved by {UserName}. {Changes}")]
    private partial void LogTaskSaved(string taskName, string userName, string changes);

    [LoggerMessage(EventId = 2002, Level = LogLevel.Warning, Message = "Task '{TaskName}' deleted by {UserName}. It ran: {CommandLine}")]
    private partial void LogTaskDeleted(string taskName, string userName, string commandLine);
}
