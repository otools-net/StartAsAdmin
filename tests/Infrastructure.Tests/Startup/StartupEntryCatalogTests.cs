using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Startup;

public sealed class StartupEntryCatalogTests : IDisposable
{
    private readonly TemporaryFolder _backupFolder = new();
    private readonly IStartupSourceProvider _registry = Provider(StartupSourceKind.Registry);
    private readonly IStartupSourceProvider _folders = Provider(StartupSourceKind.StartupFolder);
    private readonly StartupEntryCatalog _catalog;

    public StartupEntryCatalogTests() =>
        _catalog = new StartupEntryCatalog(
            [_registry, _folders],
            new StartupEntryBackup(_backupFolder.Path, new FakeTimeProvider(TestData.Logon)));

    public void Dispose() => _backupFolder.Dispose();

    [Fact]
    public void GetAll_MergesProvidersSortedByName()
    {
        _registry.GetEntries().Returns([Entry("Zed", StartupSourceKind.Registry)]);
        _folders.GetEntries().Returns([Entry("Alpha", StartupSourceKind.StartupFolder)]);

        var result = _catalog.GetAll();

        Assert.Equal(["Alpha", "Zed"], result.Entries.Select(e => e.Name));
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void GetAll_FailingProvider_IsReportedButOthersStillLoad()
    {
        _registry.GetEntries().Throws(new UnauthorizedAccessException("denied"));
        _folders.GetEntries().Returns([Entry("Alpha", StartupSourceKind.StartupFolder)]);

        var result = _catalog.GetAll();

        Assert.Single(result.Entries);
        Assert.Contains("denied", Assert.Single(result.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void SetEnabled_RoutesToProviderOfEntrySource()
    {
        var entry = Entry("App", StartupSourceKind.StartupFolder);

        _catalog.SetEnabled(entry, false);

        _folders.Received(1).SetEnabled(entry, false);
        _registry.DidNotReceiveWithAnyArgs().SetEnabled(default!, default);
    }

    [Fact]
    public void Delete_WritesBackupBeforeDeleting()
    {
        var entry = Entry("Core Temp", StartupSourceKind.Registry);

        var backupPath = _catalog.Delete(entry);

        Assert.True(File.Exists(backupPath));
        Assert.Contains("Core Temp", File.ReadAllText(backupPath), StringComparison.Ordinal);
        _registry.Received(1).Delete(entry);
    }

    [Fact]
    public void Delete_StartupFolderEntry_CopiesShortcut()
    {
        using var source = new TemporaryFolder();
        var shortcut = source.CreateFile("App.lnk", "shortcut-bytes");

        _catalog.Delete(Entry("App", StartupSourceKind.StartupFolder) with { FilePath = shortcut });

        Assert.Single(Directory.GetFiles(_backupFolder.Path, "*.lnk"));
    }

    [Fact]
    public void UnknownSource_Throws() =>
        Assert.Throws<InvalidOperationException>(() => _catalog.SetEnabled(Entry("t", StartupSourceKind.ScheduledTask), true));

    [Theory]
    [InlineData("Core Temp", "Core Temp")]
    [InlineData("a/b:c*?", "a_b_c__")]
    public void SafeFileName_ReplacesInvalidCharacters(string name, string expected) =>
        Assert.Equal(expected, StartupEntryBackup.SafeFileName(name));

    private static IStartupSourceProvider Provider(StartupSourceKind kind)
    {
        var provider = Substitute.For<IStartupSourceProvider>();
        provider.Kind.Returns(kind);
        provider.GetEntries().Returns([]);
        return provider;
    }

    private static StartupEntry Entry(string name, StartupSourceKind source) => new()
    {
        Id = $"{source}|{name}",
        Name = name,
        Command = "C:\\app.exe",
        Source = source,
        Scope = StartupScope.CurrentUser,
        Location = "loc",
    };
}
