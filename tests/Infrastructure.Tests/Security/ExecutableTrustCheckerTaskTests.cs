using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Security;

public sealed class ExecutableTrustCheckerTaskTests : IDisposable
{
    private static readonly string _system32 = Environment.SystemDirectory;
    private static readonly string _cmd = Path.Combine(_system32, "cmd.exe");
    private static readonly string _notepad = Path.Combine(_system32, "notepad.exe");

    private readonly ExecutableTrustChecker _checker = new();
    private readonly TemporaryFolder _userFolder = new();

    public void Dispose() => _userFolder.Dispose();

    [Fact]
    public void TrustedProgramWithoutArguments_IsTrustedWithoutWarnings()
    {
        var report = _checker.Check(Task(_notepad));

        Assert.True(report.IsTrusted, string.Join(Environment.NewLine, report.Issues));
        Assert.Empty(report.Warnings!);
    }

    [Fact]
    public void ScriptHostRunningAUserWritableScript_IsBlocked()
    {
        var script = _userFolder.CreateFile("run.bat", "@echo off");

        var report = _checker.Check(Task(_cmd, $"/c \"{script}\""));

        Assert.False(report.IsTrusted);
        Assert.Contains(report.Issues, i => i.Contains(script, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.Warnings!, w => w.Contains("cmd.exe", StringComparison.Ordinal));
    }

    [Fact]
    public void ScriptHostRunningASystemFile_IsTrustedButWarns()
    {
        var report = _checker.Check(Task(_cmd, $"/c {Path.Combine(_system32, "whoami.exe")}"));

        Assert.True(report.IsTrusted, string.Join(Environment.NewLine, report.Issues));
        Assert.Single(report.Warnings!);
    }

    [Fact]
    public void UserWritableDllGivenToRundll32_IsBlocked()
    {
        var dll = _userFolder.CreateFile("evil.dll");

        var report = _checker.Check(Task(Path.Combine(_system32, "rundll32.exe"), $"{dll},EntryPoint"));

        Assert.False(report.IsTrusted);
    }

    [Fact]
    public void ScriptThatDoesNotExistYetInAUserFolder_IsBlocked()
    {
        var missing = Path.Combine(_userFolder.Path, "later", "run.ps1");

        var report = _checker.Check(Task(_notepad, missing));

        Assert.False(report.IsTrusted);
        Assert.Contains(report.Issues, i => i.Contains("does not exist yet", StringComparison.Ordinal));
    }

    [Fact]
    public void UserWritableDataFileForANormalProgram_OnlyWarns()
    {
        var notes = _userFolder.CreateFile("notes.txt");

        var report = _checker.Check(Task(_notepad, $"\"{notes}\""));

        Assert.True(report.IsTrusted, string.Join(Environment.NewLine, report.Issues));
        Assert.Contains(report.Warnings!, w => w.Contains(notes, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void UserWritableWorkingFolder_IsBlocked()
    {
        var report = _checker.Check(Task(_notepad) with { WorkingDirectory = _userFolder.Path });

        Assert.False(report.IsTrusted);
        Assert.Contains(report.Issues, i => i.StartsWith("Working folder", StringComparison.Ordinal));
    }

    [Fact]
    public void WorkingFolderSameAsProgramFolder_IsNotCheckedTwice()
    {
        var report = _checker.Check(Task(_notepad) with { WorkingDirectory = _system32 + Path.DirectorySeparatorChar });

        Assert.True(report.IsTrusted, string.Join(Environment.NewLine, report.Issues));
    }

    [Fact]
    public void NetworkPathInArguments_IsBlocked()
    {
        var report = _checker.Check(Task(_notepad, @"\\server\share\x.txt"));

        Assert.False(report.IsTrusted);
    }

    [Fact]
    public void UrlForAScriptHost_IsBlocked_ButNotForANormalProgram()
    {
        Assert.False(_checker.Check(Task(Path.Combine(_system32, "mshta.exe"), "http://example.test/a.hta")).IsTrusted);
        Assert.True(_checker.Check(Task(_notepad, "https://example.test/")).IsTrusted);
    }

    private static ManagedTask Task(string executable, string arguments = "") => new()
    {
        Name = "Probe",
        ExecutablePath = executable,
        Arguments = arguments,
    };
}
