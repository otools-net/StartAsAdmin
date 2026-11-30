using Otools.Net.StartAsAdmin.App.Services;

namespace Otools.Net.StartAsAdmin.App.Tests.Services;

public sealed class ShellServiceTests
{
    [Theory]
    [InlineData("http://example.com/")]
    [InlineData("file:///C:/Windows/System32/cmd.exe")]
    public void OpenWebPage_RejectsAnythingButHttps(string page) =>
        Assert.Throws<ArgumentException>(() => new ShellService().OpenWebPage(new Uri(page)));
}
