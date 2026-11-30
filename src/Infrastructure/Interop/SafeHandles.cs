using Microsoft.Win32.SafeHandles;

namespace Otools.Net.StartAsAdmin.Infrastructure.Interop;

/// <summary>An access token handle closed with CloseHandle.</summary>
internal sealed class SafeTokenHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    public SafeTokenHandle()
        : base(ownsHandle: true)
    {
    }

    public SafeTokenHandle(IntPtr existingHandle)
        : base(ownsHandle: true) => SetHandle(existingHandle);

    protected override bool ReleaseHandle() => NativeMethods.CloseHandle(handle);
}

/// <summary>A window station handle closed with CloseWindowStation.</summary>
internal sealed class SafeWindowStationHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    public SafeWindowStationHandle()
        : base(ownsHandle: true)
    {
    }

    protected override bool ReleaseHandle() => NativeMethods.CloseWindowStation(handle);
}

/// <summary>A desktop handle closed with CloseDesktop.</summary>
internal sealed class SafeDesktopHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    public SafeDesktopHandle()
        : base(ownsHandle: true)
    {
    }

    protected override bool ReleaseHandle() => NativeMethods.CloseDesktop(handle);
}
