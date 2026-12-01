using Microsoft.Extensions.Logging.Abstractions;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Launching;

public sealed class SessionUserNotifierTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void AppPathFor_IsTheAppNextToTheServiceFolder() =>
        Assert.Equal(
            @"C:\Program Files\Otools.net\StartAsAdmin\StartAsAdmin.exe",
            SessionUserNotifier.AppPathFor(@"C:\Program Files\Otools.net\StartAsAdmin\service\"));

    [Fact]
    public void Notify_AppMissing_DoesNothingAndDoesNotThrow()
    {
        var notifier = new SessionUserNotifier(_folder.File("StartAsAdmin.exe"), NullLogger<SessionUserNotifier>.Instance);

        var exception = Record.Exception(() => notifier.Notify(1, LogonNotification.Started(2)));

        Assert.Null(exception);
    }

    [Fact]
    public void Notify_NotRunningAsSystem_LogsInsteadOfThrowing()
    {
        // A standard user lacks SeTcbPrivilege, so WTSQueryUserToken fails: a notification is best effort only.
        var app = _folder.CreateFile("StartAsAdmin.exe");
        var notifier = new SessionUserNotifier(app, NullLogger<SessionUserNotifier>.Instance);

        var exception = Record.Exception(() => notifier.Notify(1, LogonNotification.LaunchFailed("Monitor", "Access is denied.")));

        Assert.Null(exception);
    }
}
