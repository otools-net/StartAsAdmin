using Otools.Net.StartAsAdmin.Core.Notifications;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Shows a notification to the user signed in to a session. Never throws: a notification is best effort.</summary>
public interface ILogonNotifier
{
    void Notify(int sessionId, LogonNotification notification);
}
