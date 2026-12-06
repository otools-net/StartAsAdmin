using System.Windows;
using Forms = System.Windows.Forms;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>The app icon for the notification area (WinForms <see cref="Forms.NotifyIcon"/> needs a GDI icon).</summary>
internal static class AppIcon
{
    private const string IconResource = "/Assets/StartAsAdmin.ico";

    /// <summary>The icon in the size Windows uses for the notification area. The caller disposes it.</summary>
    public static System.Drawing.Icon LoadSmall()
    {
        using var stream = Application.GetResourceStream(new Uri(IconResource, UriKind.Relative)).Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }
}
