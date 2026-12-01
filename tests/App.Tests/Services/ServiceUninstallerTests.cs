using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;

namespace Otools.Net.StartAsAdmin.App.Tests.Services;

public sealed class ServiceUninstallerTests
{
    private readonly IServiceInstaller _installer = Substitute.For<IServiceInstaller>();
    private readonly IUninstallCleanup _cleanup = Substitute.For<IUninstallCleanup>();
    private readonly IStartupCatalog _catalog = Substitute.For<IStartupCatalog>();
    private readonly ServiceUninstaller _uninstaller;

    public ServiceUninstallerTests()
    {
        _installer.UninstallAsync(Arg.Any<CancellationToken>()).Returns(InstallFolderRemoval.Removed);
        _uninstaller = new ServiceUninstaller(_installer, _cleanup, _catalog);
    }

    [Fact]
    public async Task GetImportedEntries_ReturnsEachRememberedEntryOnce()
    {
        var entry = AppTestData.Entry("Core Temp");
        _cleanup.ReadSavedTasks().Returns(
        [
            AppTestData.Task("A") with { ImportedFrom = entry },
            AppTestData.Task("B") with { ImportedFrom = entry },
            AppTestData.Task("C"),
        ]);

        var imported = await _uninstaller.GetImportedEntriesAsync();

        Assert.Equal(entry, Assert.Single(imported));
    }

    [Fact]
    public async Task Uninstall_RestoresOnlyEntriesThatAreStillOff_AndReportsMissingOnes()
    {
        var stillOff = AppTestData.Entry("Off", enabled: false);
        var turnedOnByUser = AppTestData.Entry("On", enabled: true);
        var gone = AppTestData.Entry("Gone");
        _catalog.GetAllAsync().Returns(new StartupCatalogResult([stillOff, turnedOnByUser], []));
        _cleanup.RemoveScheduledTasks().Returns(2);

        var report = await _uninstaller.UninstallAsync(
            new UninstallOptions(RestoreStartupEntries: true, DeleteData: false),
            [stillOff with { IsEnabled = true }, turnedOnByUser, gone],
            CancellationToken.None);

        await _catalog.Received(1).SetEnabledAsync(stillOff, true);
        await _catalog.DidNotReceive().SetEnabledAsync(turnedOnByUser, Arg.Any<bool>());
        Assert.Equal(1, report.StartupEntriesRestored);
        Assert.Equal(["Gone"], report.MissingStartupEntries);
        Assert.Equal(2, report.ScheduledTasksRemoved);
        Assert.False(report.DataDeleted);
        _cleanup.DidNotReceive().DeleteData();
        Assert.Empty(report.Problems);
    }

    [Fact]
    public async Task Uninstall_WithoutRestore_LeavesStartupEntriesAlone()
    {
        await _uninstaller.UninstallAsync(new UninstallOptions(false, false), [AppTestData.Entry()], CancellationToken.None);

        await _catalog.DidNotReceive().GetAllAsync();
    }

    [Fact]
    public async Task Uninstall_DeleteData_DeletesAfterServiceIsGone()
    {
        var report = await _uninstaller.UninstallAsync(new UninstallOptions(false, DeleteData: true), [], CancellationToken.None);

        Received.InOrder(() =>
        {
            _installer.UninstallAsync(Arg.Any<CancellationToken>());
            _cleanup.DeleteData();
        });
        Assert.True(report.DataDeleted);
    }

    [Fact]
    public async Task Uninstall_FailingStep_IsReportedAndTheRestStillRuns()
    {
        _cleanup.RemoveScheduledTasks().Throws(new UnauthorizedAccessException("denied"));

        var report = await _uninstaller.UninstallAsync(new UninstallOptions(false, DeleteData: true), [], CancellationToken.None);

        Assert.Contains(report.Problems, p => p.Contains("denied", StringComparison.Ordinal));
        _cleanup.Received(1).DeleteData();
        Assert.True(report.DataDeleted);
    }

    [Fact]
    public async Task Uninstall_ServiceRemovalFails_ChangesNothingElse()
    {
        _installer.UninstallAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("sc failed"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _uninstaller.UninstallAsync(new UninstallOptions(true, true), [AppTestData.Entry()], CancellationToken.None));

        _cleanup.DidNotReceive().RemoveScheduledTasks();
        _cleanup.DidNotReceive().DeleteData();
        await _catalog.DidNotReceive().GetAllAsync();
    }

    [Fact]
    public void Summary_MentionsDeferredFolderRemovalAndKeptData()
    {
        var text = UninstallSummary.Describe(new UninstallReport { InstallFolder = InstallFolderRemoval.AfterExit, ScheduledTasksRemoved = 1 });

        Assert.Contains("deleted when you close StartAsAdmin", text, StringComparison.Ordinal);
        Assert.Contains("1 Task Scheduler task removed", text, StringComparison.Ordinal);
        Assert.Contains("kept for a reinstall", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Summary_ListsMissingEntriesAndDeletedData()
    {
        var text = UninstallSummary.Describe(new UninstallReport { StartupEntriesRestored = 2, MissingStartupEntries = ["X"], DataDeleted = true });

        Assert.Contains("2 original startup entries turned back on", text, StringComparison.Ordinal);
        Assert.Contains("Not found any more: X", text, StringComparison.Ordinal);
        Assert.Contains("saved passwords were deleted", text, StringComparison.Ordinal);
    }
}
