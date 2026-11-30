using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Security;

public sealed class FilePinningTests : IDisposable
{
    private static readonly string _cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    private readonly ExecutableTrustChecker _checker = new();
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Pin_ProgramAndScriptGivenToAScriptHost()
    {
        var script = _folder.CreateFile("run.bat", "@echo one");

        var pins = _checker.Pin(Task(_cmd, $"/c \"{script}\""));

        Assert.Equal([_cmd, script], pins.Select(p => p.Path));
        Assert.All(pins, p => Assert.Equal(64, p.Sha256.Length));
    }

    [Fact]
    public void Verify_UnchangedFiles_AllowsAndLocksThemUntilDisposed()
    {
        var exe = _folder.CreateFile("tool.exe", "v1");
        var task = Pinned(Task(exe));

        using (var check = _checker.VerifyPins(task))
        {
            Assert.Null(check.BlockReason);
            Assert.Throws<IOException>(() => File.WriteAllText(exe, "v2"));
            Assert.Throws<IOException>(() => File.Move(exe, exe + ".old"));
        }

        File.WriteAllText(exe, "v2");
    }

    [Fact]
    public void Verify_ChangedProgram_IsBlocked()
    {
        var exe = _folder.CreateFile("tool.exe", "v1");
        var task = Pinned(Task(exe));
        File.WriteAllText(exe, "evil");

        using var check = _checker.VerifyPins(task);

        Assert.Contains("changed since an administrator allowed it", check.BlockReason, StringComparison.Ordinal);
        File.WriteAllText(exe, "released"); // the failed check must not keep the file locked
    }

    [Fact]
    public void Verify_ChangedScript_IsBlocked()
    {
        var script = _folder.CreateFile("run.bat", "@echo one");
        var task = Pinned(Task(_cmd, $"/c \"{script}\""));
        File.WriteAllText(script, "@echo evil");

        using var check = _checker.VerifyPins(task);

        Assert.NotNull(check.BlockReason);
    }

    [Fact]
    public void Verify_ScriptThatAppearedAfterPinning_IsBlocked()
    {
        var script = _folder.File("later.bat");
        var task = Pinned(Task(_cmd, $"/c \"{script}\""));
        File.WriteAllText(script, "@echo evil");

        using var check = _checker.VerifyPins(task);

        Assert.Contains("was not there", check.BlockReason, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_DeletedProgram_IsBlocked()
    {
        var exe = _folder.CreateFile("tool.exe", "v1");
        var task = Pinned(Task(exe));
        File.Delete(exe);

        using var check = _checker.VerifyPins(task);

        Assert.Contains("cannot be opened", check.BlockReason, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_AllowedTaskWithoutPins_AsksToSaveAgain()
    {
        using var check = _checker.VerifyPins(Task(_cmd) with { AllowUntrustedLocation = true });

        Assert.Contains("save it again", check.BlockReason, StringComparison.Ordinal);
    }

    private ManagedTask Pinned(ManagedTask task) => task with { AllowUntrustedLocation = true, Pins = _checker.Pin(task) };

    private static ManagedTask Task(string executable, string arguments = "") => new()
    {
        Name = "Probe",
        ExecutablePath = executable,
        Arguments = arguments,
    };
}
