namespace Otools.Net.StartAsAdmin.Core;

/// <summary>Names shared by the app (installer, status) and the Windows service.</summary>
public static class ServiceIdentity
{
    /// <summary>Service name registered with the Service Control Manager.</summary>
    public const string ServiceName = "OtoolsStartAsAdmin";

    public const string DisplayName = "Otools StartAsAdmin";

    public const string Description =
        "Starts the programs configured in StartAsAdmin at logon, elevated and without UAC prompts.";

    /// <summary>File name of the service executable.</summary>
    public const string ExecutableName = "Otools.Net.StartAsAdmin.Service.exe";

    /// <summary>Sub folder (next to the app) that contains the service binaries.</summary>
    public const string BinariesFolderName = "service";

    /// <summary>Command-line switch the elevated app receives with the original user's SID.</summary>
    public const string InteractiveUserSidSwitch = "--interactive-user-sid";
}
