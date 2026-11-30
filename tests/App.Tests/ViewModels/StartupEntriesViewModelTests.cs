using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;

namespace Otools.Net.StartAsAdmin.App.Tests.ViewModels;

public sealed class StartupEntriesViewModelTests
{
    private readonly IStartupCatalog _catalog = Substitute.For<IStartupCatalog>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();
    private readonly INotificationService _notifications = Substitute.For<INotificationService>();
    private readonly IShellService _shell = Substitute.For<IShellService>();
    private readonly IWizardService _wizards = Substitute.For<IWizardService>();

    private StartupEntriesViewModel Create(AppSession? session = null, params StartupEntry[] entries)
    {
        _catalog.GetAllAsync().Returns(new StartupCatalogResult(entries, []));
        return new StartupEntriesViewModel(_catalog, _dialogs, _notifications, _shell, _wizards, session ?? AppTestData.ElevatedSession);
    }

    [Fact]
    public async Task Load_ShowsAllEntriesAndSummary()
    {
        var vm = Create(null, AppTestData.Entry("A"), AppTestData.Entry("B", enabled: false));

        await vm.LoadAsync();

        Assert.Equal(2, vm.VisibleEntries.Count);
        Assert.Equal("2 entries · 1 enabled", vm.Summary);
    }

    [Fact]
    public async Task Search_FiltersByNameOrCommand()
    {
        var vm = Create(null, AppTestData.Entry("Core Temp"), AppTestData.Entry("Spotify"));
        await vm.LoadAsync();

        vm.SearchText = "core";

        Assert.Equal("Core Temp", Assert.Single(vm.VisibleEntries).Name);
    }

    [Fact]
    public async Task SourceFilter_ShowsOnlyThatSource()
    {
        var vm = Create(null, AppTestData.Entry("Reg"), AppTestData.Entry("Folder", StartupSourceKind.StartupFolder));
        await vm.LoadAsync();

        vm.SourceFilter = StartupSourceFilter.StartupFolder;

        Assert.Equal("Folder", Assert.Single(vm.VisibleEntries).Name);
    }

    [Fact]
    public async Task Toggle_DisablesEntryThroughCatalog()
    {
        var vm = Create(null, AppTestData.Entry());
        await vm.LoadAsync();

        vm.VisibleEntries[0].IsEnabled = false;

        await _catalog.Received(1).SetEnabledAsync(Arg.Any<StartupEntry>(), false);
    }

    [Fact]
    public async Task Toggle_Failure_RevertsSwitchAndShowsError()
    {
        var vm = Create(null, AppTestData.Entry());
        await vm.LoadAsync();
        _catalog.SetEnabledAsync(Arg.Any<StartupEntry>(), Arg.Any<bool>()).ThrowsAsync(new UnauthorizedAccessException());

        vm.VisibleEntries[0].IsEnabled = false;

        Assert.True(vm.VisibleEntries[0].IsEnabled);
        _notifications.Received(1).ShowError(Arg.Any<string>(), Arg.Is<string>(m => m.Contains("administrator", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ReadOnlySession_CannotModifyMachineWideEntries()
    {
        var vm = Create(AppTestData.ReadOnlySession, AppTestData.Entry("Mine"), AppTestData.Entry("Machine", scope: StartupScope.AllUsers));
        await vm.LoadAsync();

        Assert.True(vm.VisibleEntries.Single(e => e.Name == "Mine").CanModify);
        Assert.False(vm.VisibleEntries.Single(e => e.Name == "Machine").CanModify);
        Assert.False(vm.CanMoveToStartAsAdmin);
    }

    [Fact]
    public async Task Delete_NotConfirmed_DoesNothing()
    {
        var vm = Create(null, AppTestData.Entry());
        await vm.LoadAsync();
        _dialogs.ConfirmAsync(default!, default!, default!).ReturnsForAnyArgs(false);

        await vm.DeleteCommand.ExecuteAsync(vm.VisibleEntries[0]);

        await _catalog.DidNotReceiveWithAnyArgs().DeleteAsync(default!);
    }

    [Fact]
    public async Task Delete_Confirmed_DeletesAndReportsBackup()
    {
        var vm = Create(null, AppTestData.Entry());
        await vm.LoadAsync();
        _dialogs.ConfirmAsync(default!, default!, default!).ReturnsForAnyArgs(true);
        _catalog.DeleteAsync(Arg.Any<StartupEntry>()).Returns(@"C:\backup.json");

        await vm.DeleteCommand.ExecuteAsync(vm.VisibleEntries[0]);

        _notifications.Received(1).ShowSuccess(Arg.Any<string>(), Arg.Is<string>(m => m.Contains(@"C:\backup.json", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task MoveToStartAsAdmin_OpensWizardWithEntryAndReloads()
    {
        var entry = AppTestData.Entry();
        var vm = Create(null, entry);
        await vm.LoadAsync();
        _wizards.ShowTaskEditor(null, entry).Returns(AppTestData.Task());

        await vm.MoveToStartAsAdminCommand.ExecuteAsync(vm.VisibleEntries[0]);

        await _catalog.Received(2).GetAllAsync();
        _notifications.Received(1).ShowSuccess("Moved to StartAsAdmin", Arg.Any<string>());
    }

    [Fact]
    public async Task OpenLocation_UsesFileOrLocation()
    {
        var vm = Create(null, AppTestData.Entry("App", StartupSourceKind.StartupFolder) with { FilePath = @"C:\s\App.lnk" });
        await vm.LoadAsync();

        vm.OpenLocationCommand.Execute(vm.VisibleEntries[0]);

        _shell.Received(1).ShowInExplorer(@"C:\s\App.lnk");
    }

    [Fact]
    public async Task Load_ReadErrorsAreShown()
    {
        _catalog.GetAllAsync().Returns(new StartupCatalogResult([], ["ScheduledTask: denied"]));
        var vm = new StartupEntriesViewModel(_catalog, _dialogs, _notifications, _shell, _wizards, AppTestData.ElevatedSession);

        await vm.LoadAsync();

        Assert.Equal("ScheduledTask: denied", vm.ReadErrors);
    }
}
