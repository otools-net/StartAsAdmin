using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Core.Parsing;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>
/// Shows a notification to the signed-in user: starts the app (<c>StartAsAdmin.exe --notify …</c>) in the user's
/// session with the user's own token, <b>not elevated</b>. The service cannot show anything itself (session 0).
/// The app is the copy next to the service folder, in Program Files, where standard users cannot write.
/// </summary>
public sealed partial class SessionUserNotifier(string appExecutablePath, ILogger<SessionUserNotifier> logger) : ILogonNotifier
{
    /// <summary>The app next to the service's <c>service\</c> folder.</summary>
    public static string AppPathFor(string serviceDirectory) =>
        Path.GetFullPath(Path.Combine(serviceDirectory, "..", ServiceIdentity.AppExecutableName));

    public void Notify(int sessionId, LogonNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        if (!File.Exists(appExecutablePath))
        {
            LogAppMissing(appExecutablePath);
            return;
        }

        try
        {
            using var userToken = TokenOperations.QuerySessionUserToken(sessionId);
            using var token = TokenOperations.Duplicate(userToken);
            using var environment = EnvironmentBlock.Create(token);
            var commandLine = CommandLineQuoting.Join([appExecutablePath, .. notification.ToArguments()]);
            using var process = ProcessStarter.Start(token, commandLine, Path.GetDirectoryName(appExecutablePath), environment.Pointer, hidden: false);
            LogShown(notification.Kind, sessionId);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            // Best effort: a missing notification must never affect the programs being started.
            LogFailed(ex, notification.Kind, sessionId);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Notification '{Kind}' sent to session {SessionId}.")]
    private partial void LogShown(LogonNotificationKind kind, int sessionId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not show the notification '{Kind}' in session {SessionId}.")]
    private partial void LogFailed(Exception exception, LogonNotificationKind kind, int sessionId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No notification shown: the app was not found at {Path}.")]
    private partial void LogAppMissing(string path);
}
