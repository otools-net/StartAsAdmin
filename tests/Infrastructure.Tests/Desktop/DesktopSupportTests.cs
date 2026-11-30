using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Desktop;

public sealed class DesktopSupportTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Settings_RoundTrip()
    {
        var store = new AppSettingsStore(_folder.File(@"sub\settings.json"));
        var settings = new AppSettings { Theme = AppThemePreference.Dark, FirstRunCompleted = true, DefaultAdminAccount = ".\\Admin" };

        store.Save(settings);

        Assert.Equal(settings, store.Load());
    }

    [Fact]
    public void Settings_MissingOrCorruptFile_ReturnsDefaults()
    {
        var store = new AppSettingsStore(_folder.File("settings.json"));
        Assert.Equal(new AppSettings(), store.Load());

        File.WriteAllText(_folder.File("settings.json"), "{ not json");
        Assert.Equal(new AppSettings(), store.Load());
    }

    [Fact]
    public void Settings_PathIsInsideTheGivenProfile() =>
        Assert.Equal(
            @"C:\Users\jane\AppData\Local\Otools\StartAsAdmin\settings.json",
            AppSettingsStore.PathForProfile(@"C:\Users\jane"));

    [Fact]
    public void Help_ListsTopicsInFileOrderWithHeadingTitles()
    {
        _folder.CreateFile("02-second.md", "intro\n# Second page\ntext");
        _folder.CreateFile("01-first.md", "# First page");
        _folder.CreateFile("notes.txt", "ignored");
        var library = new HelpLibrary(_folder.Path);

        var topics = library.GetTopics();

        Assert.Equal(["First page", "Second page"], topics.Select(t => t.Title));
        Assert.Equal("# First page", HelpLibrary.ReadContent(topics[0]));
    }

    [Fact]
    public void Help_FindBySlugIgnoresNumberPrefix()
    {
        _folder.CreateFile("03-managed-tasks.md", "# Managed tasks");

        Assert.Equal("03-managed-tasks", new HelpLibrary(_folder.Path).Find("managed-tasks")?.Id);
    }

    [Fact]
    public void Help_MissingFolder_HasNoTopics() =>
        Assert.Empty(new HelpLibrary(_folder.File("missing")).GetTopics());

    [Fact]
    public void ScCreate_QuotesPathAndUsesAutoStartAsLocalSystem()
    {
        var args = ServiceControlCommands.Create(@"C:\Program Files\Otools\StartAsAdmin\service\svc.exe");

        Assert.Equal(
            ["create", ServiceIdentity.ServiceName, "binPath=", "\"C:\\Program Files\\Otools\\StartAsAdmin\\service\\svc.exe\"",
             "start=", "auto", "obj=", "LocalSystem", "DisplayName=", ServiceIdentity.DisplayName],
            args);
    }

    [Fact]
    public void ScRecovery_RestartsOnFailure() =>
        Assert.Contains(ServiceControlCommands.FailureActions, ServiceControlCommands.SetRecovery());

    [Fact]
    public void ScUpdate_KeepsQuotedPath() =>
        Assert.Contains("\"C:\\x y\\svc.exe\"", ServiceControlCommands.UpdatePath(@"C:\x y\svc.exe"));

    [Fact]
    public void DirectoryCopier_CopiesNestedFilesAndOverwrites()
    {
        var source = Directory.CreateDirectory(_folder.File("src")).FullName;
        Directory.CreateDirectory(Path.Combine(source, "service"));
        File.WriteAllText(Path.Combine(source, "app.exe"), "new");
        File.WriteAllText(Path.Combine(source, "service", "svc.exe"), "svc");
        var target = _folder.File("dst");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "app.exe"), "old");

        DirectoryCopier.Copy(source, target);

        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "app.exe")));
        Assert.Equal("svc", File.ReadAllText(Path.Combine(target, "service", "svc.exe")));
    }

    [Fact]
    public void Installer_InstallFolderIsUnderProgramFiles()
    {
        var installer = new WindowsServiceInstaller(new FolderInstallPayload(_folder.Path));

        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), installer.InstallFolder, StringComparison.OrdinalIgnoreCase);
        Assert.True(Enum.IsDefined(installer.GetState()));
    }
}
