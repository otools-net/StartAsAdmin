namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>Commands understood by the StartAsAdmin service.</summary>
public enum PipeCommand
{
    GetStatus,
    GetTasks,
    SaveTask,
    DeleteTask,
    GetCredentialAccounts,
    SetCredential,
    RemoveCredential,
    TestRun,
    GetLaunchHistory,
    GetBootHistory,
    CheckExecutable,
}
