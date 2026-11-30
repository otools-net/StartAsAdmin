using System.Runtime.InteropServices;

namespace Otools.Net.StartAsAdmin.Infrastructure.Interop;

// Blittable Win32 structures. Strings are passed as IntPtr (allocated with Marshal.StringToHGlobalUni)
// so the structs work with source-generated LibraryImport marshalling.

[StructLayout(LayoutKind.Sequential)]
internal struct STARTUPINFOW
{
    public int cb;
    public IntPtr lpReserved;
    public IntPtr lpDesktop;
    public IntPtr lpTitle;
    public int dwX;
    public int dwY;
    public int dwXSize;
    public int dwYSize;
    public int dwXCountChars;
    public int dwYCountChars;
    public int dwFillAttribute;
    public int dwFlags;
    public short wShowWindow;
    public short cbReserved2;
    public IntPtr lpReserved2;
    public IntPtr hStdInput;
    public IntPtr hStdOutput;
    public IntPtr hStdError;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PROCESS_INFORMATION
{
    public IntPtr hProcess;
    public IntPtr hThread;
    public int dwProcessId;
    public int dwThreadId;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PROFILEINFOW
{
    public int dwSize;
    public int dwFlags;
    public IntPtr lpUserName;
    public IntPtr lpProfilePath;
    public IntPtr lpDefaultPath;
    public IntPtr lpServerName;
    public IntPtr lpPolicyPath;
    public IntPtr hProfile;
}

[StructLayout(LayoutKind.Sequential)]
internal struct LUID
{
    public uint LowPart;
    public int HighPart;
}

[StructLayout(LayoutKind.Sequential)]
internal struct TOKEN_PRIVILEGES_SINGLE
{
    public int PrivilegeCount;
    public LUID Luid;
    public uint Attributes;
}
