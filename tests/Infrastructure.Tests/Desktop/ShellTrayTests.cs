using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Desktop;

public sealed class ShellTrayTests
{
    [Fact]
    public async Task WaitUntilReady_WaitsForTheTaskbar()
    {
        var checks = 0;

        var ready = await ShellTray.WaitUntilReadyAsync(
            TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(1), () => ++checks >= 3, TestContext.Current.CancellationToken);

        Assert.True(ready);
        Assert.Equal(3, checks);
    }

    [Fact]
    public async Task WaitUntilReady_TaskbarNeverAppears_GivesUp()
    {
        var ready = await ShellTray.WaitUntilReadyAsync(
            TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(5), () => false, TestContext.Current.CancellationToken);

        Assert.False(ready);
    }

    [Fact]
    public void IsReady_DoesNotThrow() => Assert.Null(Record.Exception(() => ShellTray.IsReady()));
}
