using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Otools.Net.StartAsAdmin.Infrastructure.Interop;

/// <summary>Win32 functions used by StartAsAdmin. Keep signatures identical to the Windows SDK.</summary>
internal static partial class NativeMethods
{
    private const string Advapi32 = "advapi32.dll";
    private const string Kernel32 = "kernel32.dll";
    private const string Secur32 = "secur32.dll";
    private const string User32 = "user32.dll";
    private const string Userenv = "userenv.dll";
    private const string Wtsapi32 = "wtsapi32.dll";

    // ---- Handles -----------------------------------------------------------------------------

    [LibraryImport(Kernel32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CloseHandle(IntPtr handle);

    [LibraryImport(Kernel32)]
    internal static partial IntPtr GetCurrentProcess();

    [LibraryImport(Kernel32, SetLastError = true)]
    internal static partial uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);

    [LibraryImport(Kernel32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetExitCodeProcess(SafeProcessHandle process, out uint exitCode);

    [LibraryImport(User32, SetLastError = true)]
    internal static partial uint WaitForInputIdle(SafeProcessHandle process, uint milliseconds);

    [LibraryImport(User32, EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr FindWindow(string? className, string? windowName);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool AllowSetForegroundWindow(int processId);

    // ---- Logon & tokens ----------------------------------------------------------------------

    [LibraryImport(Advapi32, EntryPoint = "LogonUserW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool LogonUser(string userName, string? domain, string password, int logonType, int logonProvider, out SafeTokenHandle token);

    [LibraryImport(Advapi32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out SafeTokenHandle token);

    [LibraryImport(Advapi32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool DuplicateTokenEx(SafeTokenHandle existingToken, uint desiredAccess, IntPtr tokenAttributes, int impersonationLevel, int tokenType, out SafeTokenHandle newToken);

    [LibraryImport(Advapi32, EntryPoint = "GetTokenInformation", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetTokenInformationInt32(SafeTokenHandle token, int informationClass, out int value, int length, out int returnLength);

    [LibraryImport(Advapi32, EntryPoint = "GetTokenInformation", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetTokenInformationHandle(SafeTokenHandle token, int informationClass, out IntPtr value, int length, out int returnLength);

    [LibraryImport(Advapi32, EntryPoint = "GetTokenInformation", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetTokenInformationBuffer(SafeTokenHandle token, int informationClass, IntPtr buffer, int length, out int returnLength);

    [LibraryImport(Advapi32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetTokenInformation(SafeTokenHandle token, int informationClass, ref int value, int length);

    [LibraryImport(Advapi32, EntryPoint = "LookupPrivilegeValueW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool LookupPrivilegeValue(string? systemName, string name, out LUID luid);

    [LibraryImport(Advapi32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool AdjustTokenPrivileges(SafeTokenHandle token, [MarshalAs(UnmanagedType.Bool)] bool disableAll, ref TOKEN_PRIVILEGES_SINGLE newState, int bufferLength, IntPtr previousState, IntPtr returnLength);

    [LibraryImport(Advapi32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool AllocateLocallyUniqueId(out LUID luid);

    // ---- LSA logon (LsaLogonUser lets the service add the session's logon SID to the token) ----

    [LibraryImport(Secur32)]
    internal static partial int LsaRegisterLogonProcess(ref LSA_STRING logonProcessName, out IntPtr lsaHandle, out uint securityMode);

    [LibraryImport(Secur32)]
    internal static partial int LsaLookupAuthenticationPackage(IntPtr lsaHandle, ref LSA_STRING packageName, out uint authenticationPackage);

    [LibraryImport(Secur32)]
    internal static partial int LsaLogonUser(
        IntPtr lsaHandle,
        ref LSA_STRING originName,
        int logonType,
        uint authenticationPackage,
        IntPtr authenticationInformation,
        int authenticationInformationLength,
        ref TOKEN_GROUPS_SINGLE localGroups,
        ref TOKEN_SOURCE sourceContext,
        out IntPtr profileBuffer,
        out int profileBufferLength,
        out LUID logonId,
        out SafeTokenHandle token,
        out QUOTA_LIMITS quotas,
        out int subStatus);

    [LibraryImport(Secur32)]
    internal static partial int LsaDeregisterLogonProcess(IntPtr lsaHandle);

    [LibraryImport(Secur32)]
    internal static partial int LsaFreeReturnBuffer(IntPtr buffer);

    [LibraryImport(Advapi32)]
    internal static partial int LsaNtStatusToWinError(int status);

    // ---- Sessions ----------------------------------------------------------------------------

    [LibraryImport(Wtsapi32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool WTSQueryUserToken(uint sessionId, out SafeTokenHandle token);

    [LibraryImport(Kernel32)]
    internal static partial uint WTSGetActiveConsoleSessionId();

    [LibraryImport(Kernel32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ProcessIdToSessionId(uint processId, out uint sessionId);

    [LibraryImport(Kernel32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint clientProcessId);

    // ---- Process creation --------------------------------------------------------------------

    [LibraryImport(Advapi32, EntryPoint = "CreateProcessAsUserW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CreateProcessAsUser(
        SafeTokenHandle token,
        string? applicationName,
        IntPtr commandLine,
        IntPtr processAttributes,
        IntPtr threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles,
        uint creationFlags,
        IntPtr environment,
        string? currentDirectory,
        ref STARTUPINFOW startupInfo,
        out PROCESS_INFORMATION processInformation);

    [LibraryImport(Userenv, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CreateEnvironmentBlock(out IntPtr environment, SafeTokenHandle token, [MarshalAs(UnmanagedType.Bool)] bool inherit);

    [LibraryImport(Userenv, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool DestroyEnvironmentBlock(IntPtr environment);

    [LibraryImport(Userenv, EntryPoint = "LoadUserProfileW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool LoadUserProfile(SafeTokenHandle token, ref PROFILEINFOW profileInfo);

    // ---- Window station & desktop ------------------------------------------------------------

    [LibraryImport(User32, EntryPoint = "OpenWindowStationW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static partial SafeWindowStationHandle OpenWindowStation(string name, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint desiredAccess);

    [LibraryImport(User32, EntryPoint = "OpenDesktopW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static partial SafeDesktopHandle OpenDesktop(string name, uint flags, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint desiredAccess);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CloseWindowStation(IntPtr handle);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CloseDesktop(IntPtr handle);
}
