namespace Otools.Net.StartAsAdmin.Core;

/// <summary>Names shared by the app (installer, status) and the Windows service.</summary>
public static class ServiceIdentity
{
    /// <summary>
    /// Vendor folder of every Otools.net app: <c>Program Files\Otools.net</c>, <c>ProgramData\Otools.net</c>,
    /// <c>%LOCALAPPDATA%\Otools.net</c> and the Task Scheduler folder <c>\Otools.net</c>.
    /// </summary>
    public const string VendorFolderName = "Otools.net";

    /// <summary>Service name registered with the Service Control Manager; also the event-log source.</summary>
    public const string ServiceName = "Otools.net.StartAsAdmin";

    public const string DisplayName = "Otools.net StartAsAdmin";

    public const string Description =
        "Starts the programs configured in StartAsAdmin at logon, elevated and without UAC prompts.";

    /// <summary>File name of the service executable.</summary>
    public const string ExecutableName = "Otools.Net.StartAsAdmin.Service.exe";

    /// <summary>File name of the desktop app; the service binaries live in <see cref="BinariesFolderName"/> next to it.</summary>
    public const string AppExecutableName = "StartAsAdmin.exe";

    /// <summary>Sub folder (next to the app) that contains the service binaries.</summary>
    public const string BinariesFolderName = "service";

    /// <summary>Command-line switch the elevated app receives with the original user's SID.</summary>
    public const string InteractiveUserSidSwitch = "--interactive-user-sid";
}
