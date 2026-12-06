namespace Otools.Net.StartAsAdmin.Infrastructure.Interop;

/// <summary>Win32 constants used by the interop layer, named as in the Windows SDK headers.</summary>
internal static class Win32Constants
{
    // LogonUser
    public const int LOGON32_LOGON_INTERACTIVE = 2;
    public const int LOGON32_PROVIDER_DEFAULT = 0;

    // LsaLogonUser
    public const int SECURITY_LOGON_TYPE_INTERACTIVE = 2;
    public const int KerbInteractiveLogon = 2;
    public const uint SE_GROUP_MANDATORY = 0x00000001;
    public const uint SE_GROUP_ENABLED_BY_DEFAULT = 0x00000002;
    public const uint SE_GROUP_ENABLED = 0x00000004;
    public const uint SE_GROUP_LOGON_ID = 0xC0000000;

    // Token access rights
    public const uint TOKEN_ASSIGN_PRIMARY = 0x0001;
    public const uint TOKEN_DUPLICATE = 0x0002;
    public const uint TOKEN_QUERY = 0x0008;
    public const uint TOKEN_ADJUST_PRIVILEGES = 0x0020;
    public const uint TOKEN_ADJUST_DEFAULT = 0x0080;
    public const uint TOKEN_ADJUST_SESSIONID = 0x0100;
    public const uint MAXIMUM_ALLOWED = 0x02000000;

    // TOKEN_INFORMATION_CLASS
    public const int TokenSessionId = 12;
    public const int TokenElevationType = 18;
    public const int TokenLinkedToken = 19;
    public const int TokenLogonSid = 28;

    // TOKEN_ELEVATION_TYPE
    public const int TokenElevationTypeDefault = 1;
    public const int TokenElevationTypeFull = 2;
    public const int TokenElevationTypeLimited = 3;

    // SECURITY_IMPERSONATION_LEVEL / TOKEN_TYPE
    public const int SecurityImpersonation = 2;
    public const int TokenPrimary = 1;

    // Privileges
    public const uint SE_PRIVILEGE_ENABLED = 0x00000002;

    // CreateProcess flags
    public const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
    public const uint CREATE_NO_WINDOW = 0x08000000;

    // STARTUPINFO
    public const int STARTF_USESHOWWINDOW = 0x00000001;
    public const short SW_SHOWNORMAL = 1;
    public const short SW_HIDE = 0;

    // Wait results
    public const uint WAIT_OBJECT_0 = 0;
    public const uint WAIT_TIMEOUT = 0x00000102;
    public const uint WAIT_FAILED = 0xFFFFFFFF;

    // WTS
    public const uint INVALID_SESSION_ID = 0xFFFFFFFF;

    // Window station / desktop rights
    public const uint READ_CONTROL = 0x00020000;
    public const uint WRITE_DAC = 0x00040000;
    public const int WINSTA_ALL_ACCESS = 0x0000037F;
    public const int DESKTOP_ALL_ACCESS = 0x000001FF;
    public const int STANDARD_RIGHTS_REQUIRED = 0x000F0000;

    // PROFILEINFO
    public const int PI_NOUI = 0x00000001;

    // Errors
    public const int ERROR_LOGON_FAILURE = 1326;
    public const int ERROR_NO_TOKEN = 1008;
}
