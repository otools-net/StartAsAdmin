using NSubstitute;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.Services;

public sealed class TrayBehaviorTests
{
    private readonly ITrayIcon _icon = Substitute.For<ITrayIcon>();
    private AppSettings _current = new();

    private TrayBehavior Create()
    {
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(_ => _current);
        return new TrayBehavior(settings, _icon);
    }

    [Theory]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, false, true)]
    [InlineData(true, true, true, true)]
    [InlineData(false, false, false, false)]
    public void FollowsBothSettings(bool minimizeToTray, bool closeToTray, bool hidesOnMinimize, bool hidesOnClose)
    {
        _current = new AppSettings { MinimizeToTray = minimizeToTray, CloseToTray = closeToTray };
        var tray = Create();

        Assert.Equal(hidesOnMinimize, tray.ShouldHideOnMinimize());
        Assert.Equal(hidesOnClose, tray.ShouldHideOnClose());
    }

    [Fact]
    public void ReadsTheSettingsAtEachEvent_SoAChangeAppliesAtOnce()
    {
        var tray = Create();
        Assert.True(tray.ShouldHideOnClose());

        _current = _current with { CloseToTray = false };

        Assert.False(tray.ShouldHideOnClose());
    }

    [Fact]
    public void Exit_ClosesForRealEvenWithCloseToTray()
    {
        var tray = Create();

        tray.RequestExit();

        Assert.False(tray.ShouldHideOnClose());
    }

    [Fact]
    public void EnterAndLeave_ShowAndHideTheIcon()
    {
        var tray = Create();

        tray.EnterTray(closed: false);
        Assert.True(tray.IsInTray);
        _icon.Received(1).Show();

        tray.LeaveTray();
        Assert.False(tray.IsInTray);
        _icon.Received(1).Hide();
    }

    [Fact]
    public void Minimizing_ShowsNoHint()
    {
        var tray = Create();

        tray.EnterTray(closed: false);

        _icon.DidNotReceiveWithAnyArgs().ShowHint(default!, default!);
    }

    [Fact]
    public void FirstClose_SaysThatTheAppIsStillRunning_OnlyOnce()
    {
        var tray = Create();

        tray.EnterTray(closed: true);
        tray.LeaveTray();
        tray.EnterTray(closed: true);

        _icon.Received(1).ShowHint("StartAsAdmin is still running", Arg.Is<string>(text => text.Contains("Exit", StringComparison.Ordinal)));
    }

    [Fact]
    public void IconClicks_ReachTheWindow()
    {
        var tray = Create();
        var opened = 0;
        var exited = 0;
        tray.OpenRequested += (_, _) => opened++;
        tray.ExitRequested += (_, _) => exited++;

        _icon.OpenRequested += Raise.Event();
        _icon.ExitRequested += Raise.Event();

        Assert.Equal(1, opened);
        Assert.Equal(1, exited);
    }
}
