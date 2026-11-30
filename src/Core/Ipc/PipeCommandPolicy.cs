namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>Decides which commands need an elevated administrator as caller.</summary>
public static class PipeCommandPolicy
{
    private static readonly HashSet<PipeCommand> _privilegedCommands =
    [
        PipeCommand.SaveTask,
        PipeCommand.DeleteTask,
        PipeCommand.SetCredential,
        PipeCommand.RemoveCredential,
        PipeCommand.TestRun,
        PipeCommand.CheckTask,
    ];

    /// <summary>
    /// True for commands that change state or start processes. The service runs as SYSTEM, so letting a
    /// standard user call them would let that user run anything as an administrator.
    /// </summary>
    public static bool RequiresElevatedAdministrator(PipeCommand command) => _privilegedCommands.Contains(command);
}
