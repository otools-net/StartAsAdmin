using Otools.Net.StartAsAdmin.Core.Notifications;

namespace Otools.Net.StartAsAdmin.Core.Tests.Notifications;

public sealed class LogonNotificationTests
{
    public static TheoryData<LogonNotification> Notifications =>
    [
        LogonNotification.Started(0),
        LogonNotification.Started(3),
        LogonNotification.LaunchFailed("Core Temp", "The \"file\" is missing."),
        LogonNotification.LaunchFailed("Monitor", null),
        LogonNotification.TaskListUnusable(),
    ];

    [Theory]
    [MemberData(nameof(Notifications))]
    public void Arguments_RoundTrip(LogonNotification notification) =>
        Assert.Equal(notification, LogonNotification.Parse(notification.ToArguments()));

    [Fact]
    public void ToArguments_StartsWithTheSwitch() =>
        Assert.Equal(["--notify", "started", "2"], LogonNotification.Started(2).ToArguments());

    [Theory]
    [InlineData]
    [InlineData("--notify")]
    [InlineData("--open", "first-run")]
    [InlineData("--notify", "unknown")]
    [InlineData("--interactive-user-sid", "S-1-5-21-1", "--notify", "started")]
    public void Parse_NoNotification_ReturnsNull(params string[] args) => Assert.Null(LogonNotification.Parse(args));

    [Fact]
    public void Parse_IsCaseInsensitive() =>
        Assert.Equal(LogonNotification.Started(1), LogonNotification.Parse(["--NOTIFY", "Started", "1"]));

    [Theory]
    [InlineData("-5")]
    [InlineData("many")]
    public void Parse_BadCount_IsZero(string count) =>
        Assert.Equal(LogonNotification.Started(0), LogonNotification.Parse(["--notify", "started", count]));

    [Fact]
    public void LaunchFailed_LongTexts_AreShortened()
    {
        var notification = LogonNotification.LaunchFailed(new string('n', 300), new string('e', 2000));

        Assert.Equal(LogonNotification.MaxTaskNameLength, notification.TaskName!.Length);
        Assert.Equal(LogonNotification.MaxErrorLength, notification.Error!.Length);
        Assert.EndsWith("…", notification.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void LaunchFailed_BlankError_IsNull() => Assert.Null(LogonNotification.LaunchFailed("Monitor", "  ").Error);
}
