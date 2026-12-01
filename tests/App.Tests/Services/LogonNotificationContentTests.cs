using System.Globalization;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.Services;

public sealed class LogonNotificationContentTests
{
    private static readonly AppSettings Defaults = new();

    [Fact]
    public void Started_SaysStartAsAdminRunsAndHowManyPrograms()
    {
        var content = LogonNotificationContent.Create(LogonNotification.Started(3), Defaults);

        Assert.NotNull(content);
        Assert.Equal("StartAsAdmin is running", content.Title);
        Assert.Equal("Starting 3 programs.", content.Text);
        Assert.False(content.IsError);
    }

    [Fact]
    public void Started_OneProgram_UsesTheSingular() =>
        Assert.Equal("Starting 1 program.", LogonNotificationContent.Create(LogonNotification.Started(1), Defaults)!.Text);

    [Fact]
    public void Started_NoPrograms_SaysSo() =>
        Assert.Equal("No programs are set up to start at logon.", LogonNotificationContent.Create(LogonNotification.Started(0), Defaults)!.Text);

    [Fact]
    public void Started_TurnedOffInSettings_ShowsNothing() =>
        Assert.Null(LogonNotificationContent.Create(LogonNotification.Started(2), Defaults with { NotifyAtLogon = false }));

    [Fact]
    public void LaunchFailed_ShownEvenWhenStartNotificationIsOff()
    {
        var content = LogonNotificationContent.Create(LogonNotification.LaunchFailed("Monitor", "Access is denied."), Defaults with { NotifyAtLogon = false });

        Assert.NotNull(content);
        Assert.Equal("Could not start Monitor", content.Title);
        Assert.Equal("Access is denied.", content.Text);
        Assert.True(content.IsError);
    }

    [Fact]
    public void LaunchFailed_WithoutReason_PointsToTheApp() =>
        Assert.Equal("Open StartAsAdmin to see the details.", LogonNotificationContent.Create(LogonNotification.LaunchFailed("Monitor", null), Defaults)!.Text);

    [Fact]
    public void TaskListUnusable_IsAnError()
    {
        var content = LogonNotificationContent.Create(LogonNotification.TaskListUnusable(), Defaults with { NotifyAtLogon = false });

        Assert.NotNull(content);
        Assert.True(content.IsError);
        Assert.Equal("StartAsAdmin started nothing", content.Title);
    }

    [Fact]
    public void LongTexts_FitWhatWindowsShows()
    {
        var content = LogonNotificationContent.Create(LogonNotification.LaunchFailed(new string('n', 100), new string('e', 500)), Defaults)!;

        Assert.Equal(LogonNotificationContent.MaxTitleLength, content.Title.Length);
        Assert.Equal(LogonNotificationContent.MaxTextLength, content.Text.Length);
    }

    [Fact]
    public void Started_InRussian_UsesTheRussianPluralForms()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("ru");
            Assert.Equal("Будут запущены 5 программ.", LogonNotificationContent.Create(LogonNotification.Started(5), Defaults)!.Text);
            Assert.Equal("Будет запущена 21 программа.", LogonNotificationContent.Create(LogonNotification.Started(21), Defaults)!.Text);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }
}
