using Otools.Net.StartAsAdmin.Infrastructure.Interop;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>
/// The taskbar notification area. At sign-in the service can start the app before Explorer has created the
/// taskbar; a notification icon added then is silently lost, so the app waits for the taskbar first.
/// </summary>
public static class ShellTray
{
    private const string TaskbarWindowClass = "Shell_TrayWnd";

    /// <summary>True when the taskbar of the current session exists.</summary>
    public static bool IsReady() => NativeMethods.FindWindow(TaskbarWindowClass, null) != IntPtr.Zero;

    /// <summary>Waits until the taskbar exists. Returns false when it did not appear within <paramref name="timeout"/>.</summary>
    public static async Task<bool> WaitUntilReadyAsync(TimeSpan timeout, TimeSpan pollInterval, Func<bool>? isReady = null, CancellationToken cancellationToken = default)
    {
        isReady ??= IsReady;
        var deadline = DateTime.UtcNow + timeout;
        while (!isReady())
        {
            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(pollInterval, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }
}
