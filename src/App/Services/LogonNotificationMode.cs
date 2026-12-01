using System.Diagnostics;
using System.Windows;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Forms = System.Windows.Forms;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// <c>StartAsAdmin.exe --notify …</c>: started by the service in the signed-in user's session, as that user and not
/// elevated. Shows one notification (a notification-area balloon, which Windows 10/11 shows as a toast) and exits.
/// No window opens. Clicking the notification opens StartAsAdmin.
/// </summary>
internal static class LogonNotificationMode
{
    /// <summary>At logon the taskbar may not exist yet; an icon added before it is silently lost.</summary>
    private static readonly TimeSpan TaskbarTimeout = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan TaskbarPollInterval = TimeSpan.FromSeconds(1);

    /// <summary>Only a hint: Windows 10/11 use the accessibility setting "Dismiss notifications after".</summary>
    private const int BalloonTimeoutMilliseconds = 10_000;

    /// <summary>Removing the icon also removes the notification, so the process waits until it was closed (or this time).</summary>
    private static readonly TimeSpan MaxLifetime = TimeSpan.FromSeconds(30);

    private const string IconResource = "/Assets/StartAsAdmin.ico";

    public static async Task RunAsync(LogonNotification notification, AppSettings settings)
    {
        var content = LogonNotificationContent.Create(notification, settings);
        if (content is null)
        {
            return;
        }

        if (!await ShellTray.WaitUntilReadyAsync(TaskbarTimeout, TaskbarPollInterval))
        {
            App.LogError("No notification shown: the taskbar did not appear", new TimeoutException(content.Title));
            return;
        }

        await ShowAsync(content);
    }

    private static async Task ShowAsync(LogonNotificationContent content)
    {
        var finished = new TaskCompletionSource();
        using var icon = LoadIcon();
        using var notifyIcon = new Forms.NotifyIcon();
        notifyIcon.Icon = icon;
        notifyIcon.Text = "StartAsAdmin";
        notifyIcon.BalloonTipClosed += (_, _) => finished.TrySetResult();
        notifyIcon.BalloonTipClicked += (_, _) => OpenAppAndFinish(finished);
        notifyIcon.Click += (_, _) => OpenAppAndFinish(finished);
        notifyIcon.Visible = true;
        notifyIcon.ShowBalloonTip(BalloonTimeoutMilliseconds, content.Title, content.Text, content.IsError ? Forms.ToolTipIcon.Error : Forms.ToolTipIcon.Info);

        await Task.WhenAny(finished.Task, Task.Delay(MaxLifetime));
        notifyIcon.Visible = false;
    }

    private static System.Drawing.Icon LoadIcon()
    {
        using var stream = Application.GetResourceStream(new Uri(IconResource, UriKind.Relative)).Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    private static void OpenAppAndFinish(TaskCompletionSource finished)
    {
        try
        {
            // Same rights as this process (the signed-in user, not elevated): a normal start of the app.
            using var process = Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            App.LogError("Could not open StartAsAdmin from the notification", ex);
        }

        finished.TrySetResult();
    }
}
