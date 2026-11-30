namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>What happened to the Program Files copy during uninstall.</summary>
public enum InstallFolderRemoval
{
    /// <summary>There was no copy (the app was never installed there).</summary>
    NotPresent,

    /// <summary>The folder was deleted.</summary>
    Removed,

    /// <summary>The app runs from that folder: it is deleted as soon as the app exits.</summary>
    AfterExit,
}
