using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>
/// Runs <b>inside the user's session</b> (as the helper verb of the service exe) and lets another account
/// use the interactive desktop. Without this, a process started with the Admin account's token in the
/// user's session fails to initialise (0xC0000142). See agents/architecture/service-launch.md.
/// </summary>
public static class DesktopAccessGranter
{
    /// <summary>Command-line verb of the service exe that runs <see cref="GrantInCurrentSession"/>.</summary>
    public const string HelperVerb = "grant-desktop-access";

    private const string WindowStationName = "winsta0";
    private const string DesktopName = "default";

    /// <summary>Adds allow entries for <paramref name="sid"/> to <c>winsta0</c> and <c>winsta0\default</c> of this session.</summary>
    public static void GrantInCurrentSession(SecurityIdentifier sid)
    {
        ArgumentNullException.ThrowIfNull(sid);
        using (var station = NativeMethods.OpenWindowStation(WindowStationName, false, READ_CONTROL | WRITE_DAC))
        {
            ThrowIfInvalid(station, WindowStationName);
            Grant(station, sid, WINSTA_ALL_ACCESS | STANDARD_RIGHTS_REQUIRED);
        }

        using var desktop = NativeMethods.OpenDesktop(DesktopName, 0, false, READ_CONTROL | WRITE_DAC);
        ThrowIfInvalid(desktop, DesktopName);
        Grant(desktop, sid, DESKTOP_ALL_ACCESS | STANDARD_RIGHTS_REQUIRED);
    }

    private static void Grant(SafeHandle handle, SecurityIdentifier sid, int accessMask)
    {
        var security = new WindowObjectSecurity(handle);
        security.AllowAccess(sid, accessMask);
        security.Save(handle);
    }

    private static void ThrowIfInvalid(SafeHandle handle, string objectName)
    {
        if (handle.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not open '{objectName}' to grant access.");
        }
    }
}
