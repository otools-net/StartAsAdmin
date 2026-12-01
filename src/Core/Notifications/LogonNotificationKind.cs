namespace Otools.Net.StartAsAdmin.Core.Notifications;

/// <summary>What a <see cref="LogonNotification"/> tells the user.</summary>
public enum LogonNotificationKind
{
    /// <summary>The service handled the sign-in and starts the programs (shown unless the user turned it off).</summary>
    Started,

    /// <summary>A program could not be started (always shown).</summary>
    LaunchFailed,

    /// <summary>The task list could not be used, so nothing was started (always shown).</summary>
    TaskListUnusable,
}
