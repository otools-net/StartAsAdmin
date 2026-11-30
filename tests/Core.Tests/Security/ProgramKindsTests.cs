using Otools.Net.StartAsAdmin.Core.Security;

namespace Otools.Net.StartAsAdmin.Core.Tests.Security;

public sealed class ProgramKindsTests
{
    [Theory]
    [InlineData(@"C:\Windows\System32\cmd.exe", true)]
    [InlineData(@"C:\Windows\System32\WindowsPowerShell\v1.0\POWERSHELL.EXE", true)]
    [InlineData(@"C:\Windows\System32\rundll32.exe", true)]
    [InlineData(@"C:\Windows\System32\mshta.exe", true)]
    [InlineData(@"C:\Program Files\Hardware Monitor\Monitor.exe", false)]
    [InlineData("", false)]
    public void IsScriptHost(string path, bool expected) => Assert.Equal(expected, ProgramKinds.IsScriptHost(path));

    [Theory]
    [InlineData(@"C:\x\run.BAT", true)]
    [InlineData(@"C:\x\run.ps1", true)]
    [InlineData(@"C:\x\lib.dll", true)]
    [InlineData(@"C:\x\app.log", false)]
    [InlineData(@"C:\x\settings.json", false)]
    [InlineData(@"C:\x\folder", false)]
    public void IsCodeFile(string path, bool expected) => Assert.Equal(expected, ProgramKinds.IsCodeFile(path));
}
