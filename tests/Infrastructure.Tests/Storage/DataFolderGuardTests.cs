using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Storage;

/// <summary>
/// Runs the guard on real folders. A standard user cannot hand files to SYSTEM, so the test account is
/// the repair owner (always trusted) and tampering is simulated with ACL entries for Everyone.
/// Ownership by an untrusted user is covered in memory by <see cref="DataFolderTrustTests"/>.
/// </summary>
public sealed class DataFolderGuardTests : IDisposable
{
    private static readonly DateTimeOffset _now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly SecurityIdentifier _everyone = new(WellKnownSidType.WorldSid, null);

    private readonly TemporaryFolder _temp = new();
    private readonly DataDirectory _data;
    private readonly DataFolderGuard _guard;

    public DataFolderGuardTests()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var sandbox = CreateSandbox(identity.User!);
        var vendor = Path.Combine(sandbox, "Otools.net");
        _data = new DataDirectory(Path.Combine(vendor, "StartAsAdmin"), vendor);
        _guard = new DataFolderGuard(_data, new DataFolderTrust(identity.User!));
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Secure_NoFolderYet_CreatesItCleanly()
    {
        var report = _guard.Secure(_now);

        Assert.True(report.IsClean, string.Join(Environment.NewLine, report.Findings));
        Assert.True(Directory.Exists(_data.SecureFolder));
        Assert.True(new DirectoryInfo(_data.RootPath).GetAccessControl().AreAccessRulesProtected);
    }

    [Fact]
    public void Secure_SecondRun_FindsNothing()
    {
        _guard.Secure(_now);
        File.WriteAllText(_data.TasksFile, "[]");

        var report = _guard.Secure(_now);

        Assert.True(report.IsClean, string.Join(Environment.NewLine, report.Findings));
        Assert.True(File.Exists(_data.TasksFile));
    }

    [Fact]
    public void Secure_TaskListWritableByEveryone_QuarantinesIt()
    {
        _guard.Secure(_now);
        File.WriteAllText(_data.TasksFile, "[]");
        Grant(new FileInfo(_data.TasksFile), FileSystemRights.Modify);

        var report = _guard.Secure(_now);

        Assert.False(File.Exists(_data.TasksFile));
        Assert.NotNull(report.QuarantinedTasksFile);
        Assert.Equal([report.QuarantinedTasksFile], _data.FindQuarantinedTaskLists());
        Assert.DoesNotContain(Rules(new FileInfo(report.QuarantinedTasksFile).GetAccessControl()), r => r.IdentityReference == _everyone);
    }

    [Fact]
    public void Secure_RootWritableByEveryone_QuarantinesEvenACleanTaskList()
    {
        _guard.Secure(_now);
        File.WriteAllText(_data.TasksFile, "[]");
        Grant(new DirectoryInfo(_data.RootPath), FileSystemRights.Modify);

        var report = _guard.Secure(_now);

        Assert.NotNull(report.QuarantinedTasksFile);
        Assert.DoesNotContain(Rules(new DirectoryInfo(_data.RootPath).GetAccessControl()), r => r.IdentityReference == _everyone);
    }

    [Fact]
    public void Secure_TaskListNotMatchingItsSeal_QuarantinesAndClearsTheSeal()
    {
        _guard.Secure(_now);
        var seal = new TaskListSeal(_data.TaskSealFile);
        seal.CompleteWrite("[]"u8.ToArray());
        File.WriteAllText(_data.TasksFile, """[{"name":"forged"}]""");

        var report = _guard.Secure(_now);

        Assert.NotNull(report.QuarantinedTasksFile);
        Assert.Contains(report.Findings, f => f.Contains("seal", StringComparison.Ordinal));
        Assert.False(seal.IsPresent);
    }

    [Fact]
    public void Secure_TaskListMatchingItsSeal_IsKept()
    {
        _guard.Secure(_now);
        File.WriteAllText(_data.TasksFile, "[]");
        new TaskListSeal(_data.TaskSealFile).CompleteWrite(File.ReadAllBytes(_data.TasksFile));

        var report = _guard.Secure(_now);

        Assert.True(report.IsClean, string.Join(Environment.NewLine, report.Findings));
    }

    [Fact]
    public void Secure_TwoQuarantinesInTheSameSecond_KeepsBoth()
    {
        _guard.Secure(_now);
        for (var i = 0; i < 2; i++)
        {
            File.WriteAllText(_data.TasksFile, "[]");
            Grant(new FileInfo(_data.TasksFile), FileSystemRights.Modify);
            _guard.Secure(_now);
        }

        Assert.Equal(2, _data.FindQuarantinedTaskLists().Count);
    }

    [Fact]
    public void Secure_HistoryWritableByEveryone_RepairsWithoutQuarantine()
    {
        _guard.Secure(_now);
        File.WriteAllText(_data.TasksFile, "[]");
        File.WriteAllText(_data.HistoryDatabase, "x");
        Grant(new FileInfo(_data.HistoryDatabase), FileSystemRights.Modify);

        var report = _guard.Secure(_now);

        Assert.Single(report.Findings);
        Assert.Null(report.QuarantinedTasksFile);
        Assert.True(File.Exists(_data.TasksFile));
        Assert.DoesNotContain(Rules(new FileInfo(_data.HistoryDatabase).GetAccessControl()), r => r.IdentityReference == _everyone);
    }

    [Fact]
    public void Secure_RootIsAJunction_RemovesTheLinkAndKeepsTheTarget()
    {
        var elsewhere = Directory.CreateDirectory(Path.Combine(_temp.Path, "sandbox", "elsewhere")).FullName;
        File.WriteAllText(Path.Combine(elsewhere, "tasks.json"), "[]");
        Directory.CreateDirectory(_data.VendorFolder!);
        CreateJunction(_data.RootPath, elsewhere);

        var report = _guard.Secure(_now);

        Assert.Contains(report.Findings, f => f.Contains("link", StringComparison.Ordinal));
        Assert.False(SecurityRepair.IsLink(_data.RootPath));
        Assert.False(File.Exists(_data.TasksFile));
        Assert.True(File.Exists(Path.Combine(elsewhere, "tasks.json")));
    }

    [Fact]
    public void Secure_JunctionInsideTheFolder_IsRemovedAndQuarantines()
    {
        _guard.Secure(_now);
        File.WriteAllText(_data.TasksFile, "[]");
        var elsewhere = Directory.CreateDirectory(Path.Combine(_temp.Path, "sandbox", "elsewhere")).FullName;
        CreateJunction(_data.LogsFolder, elsewhere);

        var report = _guard.Secure(_now);

        Assert.False(Directory.Exists(_data.LogsFolder));
        Assert.True(Directory.Exists(elsewhere));
        Assert.NotNull(report.QuarantinedTasksFile);
    }

    [Fact]
    public void Secure_VendorFolderLetsEveryoneDelete_StripsOnlyTheDangerousRights()
    {
        var vendor = Directory.CreateDirectory(_data.VendorFolder!);
        Grant(vendor, FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.CreateDirectories);

        var report = _guard.Secure(_now);

        Assert.Contains(report.Findings, f => f.StartsWith(_data.VendorFolder!, StringComparison.Ordinal));
        Assert.Null(report.QuarantinedTasksFile);
        var everyone = Assert.Single(Rules(vendor.GetAccessControl()), r => r.IdentityReference == _everyone);
        Assert.Equal(0, (int)(everyone.FileSystemRights & DataFolderTrust.VendorTamperRights));
        Assert.True(everyone.FileSystemRights.HasFlag(FileSystemRights.CreateDirectories));
    }

    [Fact]
    public void Secure_CustomDataFolder_LeavesItsParentAlone()
    {
        var parent = Directory.CreateDirectory(Path.Combine(_temp.Path, "sandbox", "repo"));
        Grant(parent, FileSystemRights.Modify);
        using var identity = WindowsIdentity.GetCurrent();
        var guard = new DataFolderGuard(new DataDirectory(Path.Combine(parent.FullName, "data")), new DataFolderTrust(identity.User!));

        guard.Secure(_now);

        Assert.Contains(Rules(parent.GetAccessControl()), r => r.IdentityReference == _everyone);
    }

    /// <summary>
    /// A folder that grants only the test account: %TEMP% may also grant other specific accounts,
    /// which the guard rightly reports as untrusted on the vendor folder.
    /// </summary>
    private string CreateSandbox(SecurityIdentifier user)
    {
        var sandbox = Directory.CreateDirectory(Path.Combine(_temp.Path, "sandbox"));
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        sandbox.SetAccessControl(security);
        return sandbox.FullName;
    }

    private static void Grant(FileSystemInfo entry, FileSystemRights rights)
    {
        if (entry is DirectoryInfo directory)
        {
            var security = directory.GetAccessControl();
            security.AddAccessRule(new FileSystemAccessRule(_everyone, rights, AccessControlType.Allow));
            directory.SetAccessControl(security);
        }
        else
        {
            var file = (FileInfo)entry;
            var security = file.GetAccessControl();
            security.AddAccessRule(new FileSystemAccessRule(_everyone, rights, AccessControlType.Allow));
            file.SetAccessControl(security);
        }
    }

    private static IEnumerable<FileSystemAccessRule> Rules(FileSystemSecurity security) =>
        security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>();

    /// <summary>Junctions need no privilege (unlike symbolic links), so a standard user can plant one.</summary>
    private static void CreateJunction(string link, string target)
    {
        var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        using var process = Process.Start(new ProcessStartInfo(cmd, ["/c", "mklink", "/J", link, target])
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        })!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }
}
