using Otools.Net.StartAsAdmin.Core.Parsing;

namespace Otools.Net.StartAsAdmin.Core.Tests.Parsing;

public sealed class CommandLineSplitterTests
{
    [Theory]
    [InlineData("\"C:\\Program Files\\Core Temp\\Core Temp.exe\" /min", "C:\\Program Files\\Core Temp\\Core Temp.exe", "/min")]
    [InlineData("\"C:\\Tools\\app.exe\"", "C:\\Tools\\app.exe", "")]
    [InlineData("C:\\Program Files\\Core Temp\\Core Temp.exe /min", "C:\\Program Files\\Core Temp\\Core Temp.exe", "/min")]
    [InlineData("C:\\Tools\\app.exe", "C:\\Tools\\app.exe", "")]
    [InlineData("C:\\Tools\\app.exe.config.exe -x", "C:\\Tools\\app.exe.config.exe", "-x")]
    [InlineData("rundll32.dll something", "rundll32.dll", "something")]
    [InlineData("  ", "", "")]
    public void Split_ReturnsExecutableAndArguments(string commandLine, string expectedPath, string expectedArguments)
    {
        var (path, arguments) = CommandLineSplitter.Split(commandLine);

        Assert.Equal(expectedPath, path);
        Assert.Equal(expectedArguments, arguments);
    }

    [Fact]
    public void Split_UnterminatedQuote_ReturnsWholeTextAsPath()
    {
        var (path, arguments) = CommandLineSplitter.Split("\"C:\\Tools\\app.exe");

        Assert.Equal("C:\\Tools\\app.exe", path);
        Assert.Equal(string.Empty, arguments);
    }

    [Fact]
    public void Split_ExpandsEnvironmentVariables()
    {
        var (path, _) = CommandLineSplitter.Split("%SystemRoot%\\notepad.exe");

        Assert.Equal(Path.Combine(Environment.GetEnvironmentVariable("SystemRoot")!, "notepad.exe"), path);
    }
}
