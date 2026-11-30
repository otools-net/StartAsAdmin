using System.ComponentModel;
using System.Runtime.InteropServices;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>
/// Loads the account's registry hive (HKCU) so programs that read their settings from HKCU work.
/// The hive is intentionally not unloaded: the started program keeps using it; Windows unloads it
/// when no handles remain.
/// </summary>
internal static class UserProfileLoader
{
    public static void Load(SafeTokenHandle token, string userName)
    {
        var userNameBuffer = Marshal.StringToHGlobalUni(userName);
        try
        {
            var profile = new PROFILEINFOW
            {
                dwSize = Marshal.SizeOf<PROFILEINFOW>(),
                dwFlags = PI_NOUI,
                lpUserName = userNameBuffer,
            };

            if (!NativeMethods.LoadUserProfile(token, ref profile))
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not load the profile of '{userName}'.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(userNameBuffer);
        }
    }
}
