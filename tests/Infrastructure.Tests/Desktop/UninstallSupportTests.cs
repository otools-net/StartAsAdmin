using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Desktop;

public sealed class UninstallSupportTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Mirror_CopiesNewFilesAndDeletesStaleOnes()
    {
        var source = Directory.CreateDirectory(_folder.File("source")).FullName;
        var target = Directory.CreateDirectory(_folder.File("target")).FullName;
        Directory.CreateDirectory(Path.Combine(source, "service"));
        File.WriteAllText(Path.Combine(source, "app.dll"), "new");
        File.WriteAllText(Path.Combine(source, "service", "svc.dll"), "new");
        Directory.CreateDirectory(Path.Combine(target, "service"));
        Directory.CreateDirectory(Path.Combine(target, "old", "nested"));
        File.WriteAllText(Path.Combine(target, "app.dll"), "old");
        File.WriteAllText(Path.Combine(target, "removed.dll"), "old");
        File.WriteAllText(Path.Combine(target, "service", "removed.dll"), "old");
        File.WriteAllText(Path.Combine(target, "old", "nested", "x.dll"), "old");

        DirectoryCopier.Mirror(source, target);

        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "app.dll")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "service", "svc.dll")));
        Assert.False(File.Exists(Path.Combine(target, "removed.dll")));
        Assert.False(File.Exists(Path.Combine(target, "service", "removed.dll")));
        Assert.False(Directory.Exists(Path.Combine(target, "old")));
    }

    [Fact]
    public void Shortcut_DeleteAt_RemovesFileAndToleratesMissing()
    {
        var shortcut = _folder.CreateFile("StartAsAdmin.lnk");

        Assert.True(StartMenuShortcut.DeleteAt(shortcut));
        Assert.False(File.Exists(shortcut));
        Assert.False(StartMenuShortcut.DeleteAt(shortcut));
    }

    [Fact]
    public void ScFailure_MarkedForDelete_ExplainsWhatToClose()
    {
        var message = ServiceControlCommands.DescribeFailure("create", ServiceControlCommands.ServiceMarkedForDelete, "[SC] CreateService FAILED 1072");

        Assert.Contains("Services console", message, StringComparison.Ordinal);
        Assert.DoesNotContain("1072", message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScFailure_Other_ShowsVerbCodeAndOutput() =>
        Assert.Equal("sc.exe delete failed (5): Access denied", ServiceControlCommands.DescribeFailure("delete", 5, " Access denied \r\n"));

    [Theory]
    [InlineData(@"C:\Program Files\Otools.net\StartAsAdmin\", true)]
    [InlineData(@"C:\Program Files\Otools.net\StartAsAdmin\service", true)]
    [InlineData(@"c:\program files\otools.net\startasadmin", true)]
    [InlineData(@"C:\Program Files\Otools.net\StartAsAdmin2", false)]
    [InlineData(@"C:\Users\jane\Downloads\StartAsAdmin", false)]
    public void IsSameOrInside_ComparesWholeFolderNames(string path, bool expected) =>
        Assert.Equal(expected, InstallFolderRemover.IsSameOrInside(path, @"C:\Program Files\Otools.net\StartAsAdmin"));

    [Fact]
    public void DeferredDeleteScript_WaitsForProcessAndEscapesQuotes()
    {
        var script = InstallFolderRemover.BuildDeferredDeleteScript(4242, @"C:\Program Files\O'tools\StartAsAdmin\");

        Assert.StartsWith("Wait-Process -Id 4242 ", script, StringComparison.Ordinal);
        Assert.Contains(@"Remove-Item -LiteralPath 'C:\Program Files\O''tools\StartAsAdmin' -Recurse -Force", script, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemoveInstallFolder_NotRunningFromIt_DeletesFolderAndEmptyParent()
    {
        var install = Directory.CreateDirectory(_folder.File(@"Otools.net\StartAsAdmin\service")).Parent!.FullName;
        await File.WriteAllTextAsync(Path.Combine(install, "service", "svc.dll"), "x", TestContext.Current.CancellationToken);

        var result = await InstallFolderRemover.RemoveAsync(install, _folder.File("elsewhere"), CancellationToken.None);

        Assert.Equal(InstallFolderRemoval.Removed, result);
        Assert.False(Directory.Exists(_folder.File("Otools.net")));
        Assert.True(Directory.Exists(_folder.Path));
    }

    [Fact]
    public async Task RemoveInstallFolder_Missing_ReportsNotPresent() =>
        Assert.Equal(InstallFolderRemoval.NotPresent, await InstallFolderRemover.RemoveAsync(_folder.File("none"), _folder.Path, CancellationToken.None));

    [Fact]
    public void Cleanup_ReadsSavedTasksAndDeletesDataWithEmptyParent()
    {
        var data = new DataDirectory(_folder.File(@"Otools.net\StartAsAdmin"));
        new JsonManagedTaskRepository(EnsureFolder(data.TasksFile)).Save(TestData.Task("A"));
        File.WriteAllText(EnsureFolder(data.CredentialsFile), "{}");
        var cleanup = new UninstallCleanup(data);

        Assert.Equal("A", Assert.Single(cleanup.ReadSavedTasks()).Name);

        cleanup.DeleteData();

        Assert.False(Directory.Exists(_folder.File("Otools.net")));
    }

    [Fact]
    public void RestrictedFolderDeleter_MissingFolder_DoesNothing() =>
        Assert.Null(Record.Exception(() => RestrictedFolderDeleter.Delete(_folder.File("missing"))));

    private static string EnsureFolder(string filePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        return filePath;
    }
}
