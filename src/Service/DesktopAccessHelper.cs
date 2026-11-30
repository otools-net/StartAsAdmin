using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;

namespace Otools.Net.StartAsAdmin.Service;

/// <summary>Entry point of the <c>grant-desktop-access</c> helper verb.</summary>
internal static class DesktopAccessHelper
{
    public static int Run(string sid)
    {
        try
        {
            DesktopAccessGranter.GrantInCurrentSession(new SecurityIdentifier(sid));
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
