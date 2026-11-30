using Otools.Net.StartAsAdmin.Core.Security;

namespace Otools.Net.StartAsAdmin.Core.Tests.Security;

public sealed class CommandLineReferencesTests
{
    [Theory]
    [InlineData(@"/c C:\Users\x\run.bat", @"C:\Users\x\run.bat")]
    [InlineData(@"-ExecutionPolicy Bypass -File ""C:\Users\x\my script.ps1""", @"C:\Users\x\my script.ps1")]
    [InlineData(@"C:\Users\x\evil.dll,EntryPoint", @"C:\Users\x\evil.dll")]
    [InlineData(@"""C:\Users\x\evil.dll"",EntryPoint", @"C:\Users\x\evil.dll")]
    [InlineData(@"/log:C:\Temp\app.log", @"C:\Temp\app.log")]
    [InlineData(@"--config=D:/cfg/app.json", @"D:/cfg/app.json")]
    public void Parse_FindsLocalPathsInsideSwitchesAndEntryPoints(string arguments, string expected) =>
        Assert.Equal([expected], CommandLineReferences.Parse(arguments).LocalPaths);

    [Fact]
    public void Parse_SeveralPaths_ReturnsAllInOrder()
    {
        var references = CommandLineReferences.Parse(@"/in C:\a.txt /out ""D:\b c\d.txt""");

        Assert.Equal([@"C:\a.txt", @"D:\b c\d.txt"], references.LocalPaths);
    }

    [Fact]
    public void Parse_Url_IsNotMistakenForADrive()
    {
        var references = CommandLineReferences.Parse("http://example.test/x.hta");

        Assert.Empty(references.LocalPaths);
        Assert.Equal(["http://example.test/x.hta"], references.Urls);
    }

    [Fact]
    public void Parse_UncPath_IsANetworkReference()
    {
        var references = CommandLineReferences.Parse(@"/c \\server\share\run.cmd");

        Assert.Equal([@"\\server\share\run.cmd"], references.NetworkPaths);
        Assert.Empty(references.LocalPaths);
    }

    [Fact]
    public void Parse_DevicePaths_AreIgnoredAsNetwork()
    {
        var references = CommandLineReferences.Parse(@"\\.\pipe\x \\?\C:\long\path.txt");

        Assert.Empty(references.NetworkPaths);
        Assert.Equal([@"C:\long\path.txt"], references.LocalPaths);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/min --tray -v")]
    [InlineData(@"relative\script.bat")]
    public void Parse_NoAbsolutePaths_ReturnsNothing(string? arguments)
    {
        var references = CommandLineReferences.Parse(arguments);

        Assert.Empty(references.LocalPaths);
        Assert.Empty(references.NetworkPaths);
        Assert.Empty(references.Urls);
    }
}
