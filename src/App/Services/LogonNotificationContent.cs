using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Title and text of a logon notification, in the UI language.</summary>
/// <param name="Title">First, bold line.</param>
/// <param name="Text">Body text.</param>
/// <param name="IsError">Shown with the error icon.</param>
public sealed record LogonNotificationContent(string Title, string Text, bool IsError)
{
    /// <summary>Windows cuts notification-area titles at 63 characters (szInfoTitle).</summary>
    public const int MaxTitleLength = 63;

    /// <summary>Windows cuts notification-area texts at 255 characters (szInfo).</summary>
    public const int MaxTextLength = 255;

    /// <summary>The notification to show, or null when the user turned this kind off in Settings.</summary>
    public static LogonNotificationContent? Create(LogonNotification notification, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(settings);
        return notification.Kind switch
        {
            LogonNotificationKind.Started when !settings.NotifyAtLogon => null,
            LogonNotificationKind.Started => Build(Strings.Notify_StartedTitle, StartedText(notification.TaskCount), isError: false),
            LogonNotificationKind.LaunchFailed => Build(
                UiText.Format(Strings.Notify_LaunchFailedTitle, notification.TaskName ?? string.Empty),
                notification.Error ?? Strings.Notify_LaunchFailedNoDetails,
                isError: true),
            _ => Build(Strings.Notify_TaskListUnusableTitle, Strings.Notify_TaskListUnusableText, isError: true),
        };
    }

    private static string StartedText(int taskCount) =>
        taskCount == 0 ? Strings.Notify_StartedNoPrograms : PluralText.Format(Strings.Notify_StartedPrograms, taskCount);

    private static LogonNotificationContent Build(string title, string text, bool isError) =>
        new(Fit(title, MaxTitleLength), Fit(text, MaxTextLength), isError);

    private static string Fit(string text, int maxLength) =>
        text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "…");
}
