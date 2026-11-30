using Microsoft.Win32;
using NSubstitute;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Folders;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Folders;

public sealed class StartupFolderProviderTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly TemporaryRegistryKey _approved = new();
    private readonly IShortcutResolver _resolver = Substitute.For<IShortcutResolver>();
    private readonly StartupFolderProvider _provider;

    public StartupFolderProviderTests()
    {
        var location = new StartupFolderLocation(_folder.Path, StartupScope.CurrentUser, RegistryHive.CurrentUser, _approved.Child("StartupFolder"));
        _provider = new StartupFolderProvider([location], _resolver, TimeProvider.System);
    }

    public void Dispose()
    {
        _folder.Dispose();
        _approved.Dispose();
    }

    [Fact]
    public void GetEntries_ResolvesShortcutTargets()
    {
        var shortcut = _folder.CreateFile("Core Temp.lnk");
        _resolver.TryResolve(shortcut).Returns(("C:\\ct.exe", "/min"));

        var entry = Assert.Single(_provider.GetEntries());

        Assert.Equal("Core Temp", entry.Name);
        Assert.Equal("\"C:\\ct.exe\" /min", entry.Command);
        Assert.Equal(shortcut, entry.FilePath);
        Assert.Equal(StartupSourceKind.StartupFolder, entry.Source);
    }

    [Fact]
    public void GetEntries_UnresolvableShortcut_ShowsShortcutPath()
    {
        var shortcut = _folder.CreateFile("Broken.lnk");

        Assert.Equal($"\"{shortcut}\"", Assert.Single(_provider.GetEntries()).Command);
    }

    [Fact]
    public void GetEntries_IgnoresDesktopIni()
    {
        _folder.CreateFile("desktop.ini");
        _folder.CreateFile("script.cmd");

        Assert.Equal("script", Assert.Single(_provider.GetEntries()).Name);
    }

    [Fact]
    public void GetEntries_MissingFolder_ReturnsEmpty()
    {
        var provider = new StartupFolderProvider(
            [new StartupFolderLocation(_folder.File("missing"), StartupScope.CurrentUser, RegistryHive.CurrentUser, _approved.Child("x"))],
            _resolver,
            TimeProvider.System);

        Assert.Empty(provider.GetEntries());
    }

    [Fact]
    public void SetEnabled_StoresStateByFileName()
    {
        _folder.CreateFile("App.lnk");
        var entry = Assert.Single(_provider.GetEntries());

        _provider.SetEnabled(entry, false);

        Assert.False(Assert.Single(_provider.GetEntries()).IsEnabled);
        using var key = _approved.Open("StartupFolder");
        Assert.NotNull(key.GetValue("App.lnk"));
    }

    [Fact]
    public void Delete_RemovesFileAndApprovedValue()
    {
        var file = _folder.CreateFile("App.lnk");
        var entry = Assert.Single(_provider.GetEntries());
        _provider.SetEnabled(entry, false);

        _provider.Delete(entry);

        Assert.False(File.Exists(file));
        using var key = _approved.Open("StartupFolder");
        Assert.Null(key.GetValue("App.lnk"));
    }
}
