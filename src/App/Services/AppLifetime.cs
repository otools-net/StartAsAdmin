using System.Windows;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// Ends the app on purpose (restart, language change, sign-out). WPF raises <c>Closing</c> on the main window during
/// <see cref="Application.Shutdown()"/> too; <see cref="IsExiting"/> tells the window not to hide in the notification
/// area then.
/// </summary>
internal static class AppLifetime
{
    private static volatile bool _isExiting;

    public static bool IsExiting => _isExiting;

    /// <summary>Marks the app as exiting and shuts it down.</summary>
    public static void Shutdown()
    {
        MarkExiting();
        Application.Current.Shutdown();
    }

    /// <summary>For shutdowns that WPF starts itself, such as Windows signing out.</summary>
    public static void MarkExiting() => _isExiting = true;
}
