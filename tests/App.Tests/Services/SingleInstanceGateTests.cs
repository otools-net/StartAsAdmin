using NSubstitute;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.Services;

public sealed class SingleInstanceGateTests
{
    private static readonly TimeSpan ShortWait = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(10);

    private readonly IAppInstanceChannel _channel = Substitute.For<IAppInstanceChannel>();

    private Task<InstanceClaim> ClaimAsync(bool isRestart = false, bool isElevated = false) =>
        SingleInstanceGate.ClaimAsync(_channel, isRestart, isElevated, ShortWait, Poll);

    [Fact]
    public async Task FirstCopy_RunsAndOwnsTheSignal()
    {
        var listener = Substitute.For<IAppInstanceListener>();
        _channel.TryClaim().Returns(listener);

        var claim = await ClaimAsync();

        Assert.Equal(InstanceDecision.Run, claim.Decision);
        Assert.Same(listener, claim.Listener);
        _channel.DidNotReceive().SignalOtherCopy();
    }

    [Fact]
    public async Task SecondCopy_BringsTheRunningCopyForwardAndExits()
    {
        _channel.TryClaim().Returns((IAppInstanceListener?)null);
        _channel.SignalOtherCopy().Returns(InstanceSignalResult.Signalled);

        var claim = await ClaimAsync();

        Assert.Equal(InstanceDecision.OtherCopyShown, claim.Decision);
        _channel.Received(1).TryClaim();
    }

    [Fact]
    public async Task SecondCopy_ThatCannotReachTheOther_WarnsAndExits()
    {
        _channel.TryClaim().Returns((IAppInstanceListener?)null);
        _channel.SignalOtherCopy().Returns(InstanceSignalResult.AccessDenied);

        var claim = await ClaimAsync();

        Assert.Equal(InstanceDecision.OtherCopyUnreachable, claim.Decision);
    }

    [Fact]
    public async Task OtherCopyClosedMeanwhile_RunsAndTakesItsPlace()
    {
        var listener = Substitute.For<IAppInstanceListener>();
        _channel.TryClaim().Returns(null, listener);
        _channel.SignalOtherCopy().Returns(InstanceSignalResult.NotFound);

        var claim = await ClaimAsync();

        Assert.Equal(InstanceDecision.Run, claim.Decision);
        Assert.Same(listener, claim.Listener);
    }

    [Fact]
    public async Task Restart_WaitsForTheOldCopyToExit()
    {
        var listener = Substitute.For<IAppInstanceListener>();
        _channel.TryClaim().Returns(null, null, listener);

        var claim = await ClaimAsync(isRestart: true);

        Assert.Equal(InstanceDecision.Run, claim.Decision);
        Assert.Same(listener, claim.Listener);
        _channel.DidNotReceive().SignalOtherCopy();
    }

    [Fact]
    public async Task Restart_OldCopyDoesNotExit_OpensAnyway()
    {
        _channel.TryClaim().Returns((IAppInstanceListener?)null);

        var claim = await ClaimAsync(isRestart: true);

        Assert.Equal(InstanceDecision.Run, claim.Decision);
        Assert.Null(claim.Listener);
        _channel.DidNotReceive().SignalOtherCopy();
    }

    [Fact]
    public async Task AdministratorCopy_IgnoresANameThatNoStartAsAdminProcessStandsBehind()
    {
        _channel.TryClaim().Returns((IAppInstanceListener?)null);
        _channel.IsOtherCopyRunning().Returns(false);

        var claim = await ClaimAsync(isElevated: true);

        Assert.Equal(InstanceDecision.Run, claim.Decision);
        _channel.DidNotReceive().SignalOtherCopy();
    }

    [Fact]
    public async Task AdministratorCopy_BringsARealRunningCopyForward()
    {
        _channel.TryClaim().Returns((IAppInstanceListener?)null);
        _channel.IsOtherCopyRunning().Returns(true);
        _channel.SignalOtherCopy().Returns(InstanceSignalResult.Signalled);

        var claim = await ClaimAsync(isElevated: true);

        Assert.Equal(InstanceDecision.OtherCopyShown, claim.Decision);
    }

    [Fact]
    public async Task StandardCopy_DoesNotNeedTheProcessCheck()
    {
        _channel.TryClaim().Returns((IAppInstanceListener?)null);
        _channel.SignalOtherCopy().Returns(InstanceSignalResult.Signalled);

        await ClaimAsync(isElevated: false);

        _channel.DidNotReceive().IsOtherCopyRunning();
    }
}
