using System.Globalization;

namespace Otools.Net.StartAsAdmin.Core.Notifications;

/// <summary>
/// A notification for the signed-in user about the logon run. The service (session 0) cannot show anything on the
/// user's desktop, so it starts the app as that user with these arguments (<c>--notify …</c>); the app shows the
/// notification in the user's language and exits.
/// </summary>
/// <param name="Kind">What happened.</param>
/// <param name="TaskCount">Programs the logon run starts (<see cref="LogonNotificationKind.Started"/>).</param>
/// <param name="TaskName">The program that did not start (<see cref="LogonNotificationKind.LaunchFailed"/>).</param>
/// <param name="Error">Why it did not start (<see cref="LogonNotificationKind.LaunchFailed"/>).</param>
public sealed record LogonNotification(LogonNotificationKind Kind, int TaskCount = 0, string? TaskName = null, string? Error = null)
{
    public const string Switch = "--notify";

    /// <summary>Longest task name passed on; a notification shows only a few lines anyway.</summary>
    public const int MaxTaskNameLength = 100;

    /// <summary>Longest error text passed on.</summary>
    public const int MaxErrorLength = 500;

    private const string StartedValue = "started";
    private const string LaunchFailedValue = "failed";
    private const string TaskListUnusableValue = "task-list-unusable";

    public static LogonNotification Started(int taskCount) => new(LogonNotificationKind.Started, TaskCount: Math.Max(0, taskCount));

    public static LogonNotification LaunchFailed(string taskName, string? error) =>
        new(LogonNotificationKind.LaunchFailed, TaskName: Shorten(taskName, MaxTaskNameLength), Error: ShortenOrNull(error, MaxErrorLength));

    public static LogonNotification TaskListUnusable() => new(LogonNotificationKind.TaskListUnusable);

    /// <summary>The app's command-line arguments for this notification (without the program path).</summary>
    public IReadOnlyList<string> ToArguments() => Kind switch
    {
        LogonNotificationKind.Started => [Switch, StartedValue, TaskCount.ToString(CultureInfo.InvariantCulture)],
        LogonNotificationKind.LaunchFailed => [Switch, LaunchFailedValue, TaskName ?? string.Empty, Error ?? string.Empty],
        _ => [Switch, TaskListUnusableValue],
    };

    /// <summary>The notification requested on the command line, or null when the app was started normally.</summary>
    public static LogonNotification? Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Count < 2 || !string.Equals(args[0], Switch, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var value = args[1].ToLowerInvariant();
        return value switch
        {
            StartedValue => Started(args.Count > 2 && int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? count : 0),
            LaunchFailedValue => LaunchFailed(args.Count > 2 ? args[2] : string.Empty, args.Count > 3 ? args[3] : null),
            TaskListUnusableValue => TaskListUnusable(),
            _ => null,
        };
    }

    private static string Shorten(string? text, int maxLength)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        return trimmed.Length <= maxLength ? trimmed : string.Concat(trimmed.AsSpan(0, maxLength - 1), "…");
    }

    private static string? ShortenOrNull(string? text, int maxLength) =>
        string.IsNullOrWhiteSpace(text) ? null : Shorten(text, maxLength);
}
