using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Security;

public sealed class ExecutableTrustCheckerTests
{
    [Fact]
    public void Check_SystemExecutable_IsTrusted()
    {
        var notepad = Path.Combine(Environment.SystemDirectory, "notepad.exe");

        var report = ExecutableTrustChecker.CheckExecutable(notepad);

        Assert.True(report.IsTrusted, string.Join(Environment.NewLine, report.Issues));
    }

    [Fact]
    public void Check_FileInUserTempFolder_IsNotTrusted()
    {
        using var folder = new TemporaryFolder();
        var exe = folder.CreateFile("tool.exe");

        var report = ExecutableTrustChecker.CheckExecutable(exe);

        Assert.False(report.IsTrusted);
        Assert.NotEmpty(report.Issues);
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"C:\does\not\exist.exe")]
    public void Check_MissingFile_IsNotTrusted(string path)
    {
        var report = ExecutableTrustChecker.CheckExecutable(path);

        Assert.False(report.IsTrusted);
        Assert.Contains("does not exist", Assert.Single(report.Issues), StringComparison.Ordinal);
    }
}
