using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Desktop;

/// <summary>Real named events, with a test-only name per test so a running StartAsAdmin is never touched.</summary>
public sealed class AppInstanceChannelTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private static AppInstanceChannel CreateChannel(string name)
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new AppInstanceChannel(name, identity.User!);
    }

    private static string NewName() => $@"Local\Otools.Tests.{Guid.NewGuid():N}";

    [Fact]
    public void FirstClaimWins_SecondFindsTheOwner()
    {
        var channel = CreateChannel(NewName());

        using var first = channel.TryClaim();
        using var second = channel.TryClaim();

        Assert.NotNull(first);
        Assert.Null(second);
    }

    [Fact]
    public void AfterTheOwnerExits_TheNextCopyCanClaim()
    {
        var channel = CreateChannel(NewName());
        channel.TryClaim()!.Dispose();

        using var next = channel.TryClaim();

        Assert.NotNull(next);
    }

    [Fact]
    public void Signal_ReachesTheOwner()
    {
        var channel = CreateChannel(NewName());
        using var owner = channel.TryClaim()!;
        using var received = new ManualResetEventSlim();
        owner.Listen(received.Set);

        var result = channel.SignalOtherCopy();

        Assert.Equal(InstanceSignalResult.Signalled, result);
        Assert.True(received.Wait(Timeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Signal_SentBeforeListening_IsNotLost()
    {
        var channel = CreateChannel(NewName());
        using var owner = channel.TryClaim()!;
        Assert.Equal(InstanceSignalResult.Signalled, channel.SignalOtherCopy());
        using var received = new ManualResetEventSlim();

        owner.Listen(received.Set);

        Assert.True(received.Wait(Timeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Signal_WithoutOwner_IsNotFound() =>
        Assert.Equal(InstanceSignalResult.NotFound, CreateChannel(NewName()).SignalOtherCopy());

    /// <summary>The gate then opens the app without owning the signal, rather than waiting for a copy that is not there.</summary>
    [Fact]
    public void NameTakenByAnotherKindOfObject_CannotBeClaimedOrSignalled()
    {
        var name = NewName();
        using var squatter = new Mutex(false, name);
        var channel = CreateChannel(name);

        Assert.Null(channel.TryClaim());
        Assert.Equal(InstanceSignalResult.NotFound, channel.SignalOtherCopy());
    }

    [Theory]
    [InlineData("StartAsAdmin.dll", "Otools.net", true)]
    [InlineData("STARTASADMIN.DLL", "Otools.net", true)]
    [InlineData("Otools.Net.StartAsAdmin.Service.dll", "Otools.net", false)]
    [InlineData("StartAsAdmin.dll", "Someone else", false)]
    [InlineData(null, null, false)]
    public void OnlyTheAppExeCounts(string? originalFileName, string? company, bool expected) =>
        Assert.Equal(expected, AppInstanceChannel.IsAppImage(originalFileName, company));

    /// <remarks>
    /// The test host itself must not count. A StartAsAdmin that is open on the dev machine is a real other copy, so the
    /// check may then say true (or false, for an elevated copy that this process cannot read).
    /// </remarks>
    [Fact]
    public void ProcessCheck_NeverReportsACopyThatIsNotThere() =>
        Assert.True(!CreateChannel(NewName()).IsOtherCopyRunning() || IsStartAsAdminRunningHere());

    private static bool IsStartAsAdminRunningHere()
    {
        using var self = System.Diagnostics.Process.GetCurrentProcess();
        return System.Diagnostics.Process.GetProcessesByName("StartAsAdmin").Any(p => p.SessionId == self.SessionId);
    }
}
