using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.ViewModels;

public sealed class DashboardAndSettingsViewModelTests
{
    private static readonly DateTimeOffset _now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private readonly IStartAsAdminService _service = Substitute.For<IStartAsAdminService>();
    private readonly IServiceUninstaller _uninstaller = Substitute.For<IServiceUninstaller>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    [Fact]
    public async Task Dashboard_Load_FillsKpisAndCharts()
    {
        var logon = _now.AddHours(-1);
        _service.GetTasksAsync().Returns([AppTestData.Task()]);
        _service.GetLaunchHistoryAsync(Arg.Any<int>()).Returns(
        [
            new LaunchRecord { TaskId = Guid.NewGuid(), TaskName = "Core Temp", LogonTime = logon, StartedTime = logon.AddSeconds(10), ReadyTime = logon.AddSeconds(12), Succeeded = true },
        ]);
        _service.GetBootHistoryAsync(Arg.Any<int>()).Returns([new BootRecord(_now.AddHours(-2), TimeSpan.FromSeconds(40), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(25))]);
        var vm = new DashboardViewModel(_service, new FakeTimeProvider(_now));

        await vm.LoadAsync();

        Assert.Null(vm.ErrorMessage);
        Assert.Equal("1", vm.EnabledTasksText);
        Assert.Single(vm.LastLogonBars);
        Assert.Single(vm.BootBars);
        Assert.Single(vm.RecentLaunches);
        Assert.True(vm.HasLastLogonBars);
        Assert.Contains("40", vm.LastBootText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Dashboard_QuarantinedTaskList_ShowsWarningWithTheFile()
    {
        const string quarantined = @"C:\ProgramData\Otools.net\StartAsAdmin\tasks.json.quarantined-20261130-120000";
        _service.GetTasksAsync().Returns([]);
        _service.GetStatusAsync().Returns(new ServiceStatusInfo("1.0", _now, 0, @"C:\data", [quarantined]));
        var vm = new DashboardViewModel(_service, new FakeTimeProvider(_now));

        await vm.LoadAsync();

        Assert.Contains(quarantined, vm.QuarantineMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Dashboard_NothingQuarantined_ShowsNoWarning()
    {
        _service.GetTasksAsync().Returns([]);
        _service.GetStatusAsync().Returns(new ServiceStatusInfo("1.0", _now, 0, @"C:\data"));
        var vm = new DashboardViewModel(_service, new FakeTimeProvider(_now));

        await vm.LoadAsync();

        Assert.Null(vm.QuarantineMessage);
    }

    [Fact]
    public async Task Dashboard_ServiceDown_ShowsError()
    {
        _service.GetTasksAsync().ThrowsAsync(new ServiceUnavailableException("not running"));
        var vm = new DashboardViewModel(_service, new FakeTimeProvider(_now));

        await vm.LoadAsync();

        Assert.Equal("not running", vm.ErrorMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public void LaunchRow_DescribesFailure()
    {
        var row = LaunchRow.From(new LaunchRecord { TaskId = Guid.NewGuid(), TaskName = "x", Trigger = LaunchTrigger.TestRun, Succeeded = false, ErrorMessage = "denied" });

        Assert.Equal("Test run", row.Trigger);
        Assert.Equal("denied", row.Status);
        Assert.Equal("—", row.StartDuration);
    }

    [Fact]
    public async Task Settings_SaveAccount_StoresAndRemembersDefault()
    {
        var (vm, settings, notifications) = CreateSettings(ServiceState.Running);
        vm.NewAccountName = @" .\Admin ";
        vm.NewAccountPassword = "pw";

        await vm.SaveAccountCommand.ExecuteAsync(null);

        await _service.Received(1).SetCredentialAsync(@".\Admin", "pw");
        settings.Received(1).Update(Arg.Any<Func<AppSettings, AppSettings>>());
        Assert.Equal(string.Empty, vm.NewAccountPassword);
        notifications.Received(1).ShowSuccess("Account saved", Arg.Any<string>());
    }

    [Fact]
    public async Task Settings_SaveAccount_WithoutPassword_ShowsError()
    {
        var (vm, _, notifications) = CreateSettings(ServiceState.Running);
        vm.NewAccountName = @".\Admin";

        await vm.SaveAccountCommand.ExecuteAsync(null);

        await _service.DidNotReceiveWithAnyArgs().SetCredentialAsync(default!, default!);
        notifications.Received(1).ShowError("Account not saved", Arg.Any<string>());
    }

    [Fact]
    public async Task Settings_NoAccounts_ShowsTheFormDirectly()
    {
        var (vm, _, _) = CreateSettings(ServiceState.Running);

        await vm.LoadAsync();

        Assert.False(vm.HasAccounts);
        Assert.True(vm.IsAccountFormVisible);
    }

    [Fact]
    public async Task Settings_WithAccounts_HidesTheFormUntilAddAccount()
    {
        var (vm, _, _) = CreateSettings(ServiceState.Running);
        _service.GetCredentialAccountsAsync().Returns([$"{Environment.MachineName}\\Admin", "CONTOSO\\jane"]);

        await vm.LoadAsync();

        Assert.Equal(["Admin", "CONTOSO\\jane"], vm.Accounts);
        Assert.False(vm.IsAccountFormVisible);

        vm.AddAccountCommand.Execute(null);

        Assert.True(vm.IsAccountFormVisible);
        Assert.Equal(string.Empty, vm.NewAccountName);

        vm.CancelAccountFormCommand.Execute(null);

        Assert.False(vm.IsAccountFormVisible);
    }

    [Fact]
    public async Task Settings_ChangePassword_OpensTheFormForThatAccount_AndSavingClosesIt()
    {
        var (vm, _, _) = CreateSettings(ServiceState.Running);
        _service.GetCredentialAccountsAsync().Returns(["Admin"]);
        await vm.LoadAsync();

        vm.ChangePasswordCommand.Execute("Admin");
        Assert.True(vm.IsAccountFormVisible);
        Assert.Equal("Admin", vm.NewAccountName);

        vm.NewAccountPassword = "new";
        await vm.SaveAccountCommand.ExecuteAsync(null);

        await _service.Received(1).SetCredentialAsync("Admin", "new");
        Assert.False(vm.IsAccountFormVisible);
    }

    [Fact]
    public async Task Settings_Load_ServiceStoppedSkipsAccounts()
    {
        var (vm, _, _) = CreateSettings(ServiceState.Stopped);

        await vm.LoadAsync();

        Assert.Equal("Stopped", vm.ServiceStateText);
        Assert.True(vm.IsServiceInstalled);
        await _service.DidNotReceiveWithAnyArgs().GetCredentialAccountsAsync();
    }

    [Fact]
    public void Settings_ChangingTheme_AppliesAndSaves()
    {
        var themes = Substitute.For<IAppThemeService>();
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(new AppSettings());
        var vm = new SettingsViewModel(settings, themes, Substitute.For<IServiceInstaller>(), Substitute.For<IServiceUninstaller>(), _service,
            Substitute.For<IDialogService>(), Substitute.For<INotificationService>(), Substitute.For<IWizardService>(), Substitute.For<IElevationService>(), AppTestData.ElevatedSession);

        vm.Theme = AppThemePreference.Dark;

        themes.Received(1).Apply(AppThemePreference.Dark);
        settings.Received(1).Update(Arg.Any<Func<AppSettings, AppSettings>>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Settings_LogonNotification_ShowsAndSavesTheChoice(bool saved)
    {
        var current = new AppSettings { NotifyAtLogon = saved };
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(_ => current);
        settings.When(s => s.Update(Arg.Any<Func<AppSettings, AppSettings>>())).Do(call => current = call.Arg<Func<AppSettings, AppSettings>>()(current));
        var vm = new SettingsViewModel(settings, Substitute.For<IAppThemeService>(), Substitute.For<IServiceInstaller>(), Substitute.For<IServiceUninstaller>(), _service,
            Substitute.For<IDialogService>(), Substitute.For<INotificationService>(), Substitute.For<IWizardService>(), Substitute.For<IElevationService>(), AppTestData.ReadOnlySession);
        Assert.Equal(saved, vm.NotifyAtLogon);

        vm.NotifyAtLogon = !saved;

        Assert.Equal(!saved, current.NotifyAtLogon);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Settings_NotificationArea_ShowsAndSavesBothChoices(bool saved)
    {
        var current = new AppSettings { MinimizeToTray = saved, CloseToTray = saved };
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(_ => current);
        settings.When(s => s.Update(Arg.Any<Func<AppSettings, AppSettings>>())).Do(call => current = call.Arg<Func<AppSettings, AppSettings>>()(current));
        var vm = new SettingsViewModel(settings, Substitute.For<IAppThemeService>(), Substitute.For<IServiceInstaller>(), Substitute.For<IServiceUninstaller>(), _service,
            Substitute.For<IDialogService>(), Substitute.For<INotificationService>(), Substitute.For<IWizardService>(), Substitute.For<IElevationService>(), AppTestData.ReadOnlySession);
        Assert.Equal(saved, vm.MinimizeToTray);
        Assert.Equal(saved, vm.CloseToTray);

        vm.MinimizeToTray = !saved;
        Assert.Equal(!saved, current.MinimizeToTray);
        Assert.Equal(saved, current.CloseToTray);

        vm.CloseToTray = !saved;
        Assert.Equal(!saved, current.CloseToTray);
    }

    [Fact]
    public async Task Settings_Uninstall_Cancelled_ChangesNothing()
    {
        var (vm, _, _) = CreateSettings(ServiceState.Running);
        var imported = new[] { AppTestData.Entry() };
        _uninstaller.GetImportedEntriesAsync().Returns(imported);
        _dialogs.AskUninstallOptionsAsync(1).Returns((UninstallOptions?)null);

        await vm.UninstallServiceCommand.ExecuteAsync(null);

        await _uninstaller.DidNotReceiveWithAnyArgs().UninstallAsync(default!, default!, default);
    }

    [Fact]
    public async Task Settings_Uninstall_PassesChoicesAndReportsProblems()
    {
        var (vm, _, notifications) = CreateSettings(ServiceState.Running);
        var imported = new[] { AppTestData.Entry() };
        var options = new UninstallOptions(RestoreStartupEntries: true, DeleteData: false);
        _uninstaller.GetImportedEntriesAsync().Returns(imported);
        _dialogs.AskUninstallOptionsAsync(1).Returns(options);
        _uninstaller.UninstallAsync(options, imported, Arg.Any<CancellationToken>())
            .Returns(new UninstallReport { StartupEntriesRestored = 1, Problems = ["Remove the Task Scheduler tasks: denied"] });

        await vm.UninstallServiceCommand.ExecuteAsync(null);

        notifications.Received(1).ShowSuccess("StartAsAdmin uninstalled", Arg.Is<string>(s => s.Contains("1 original startup entry turned back on", StringComparison.Ordinal)));
        await _dialogs.Received(1).ShowErrorAsync("Some clean-up steps failed", Arg.Is<string>(s => s.Contains("denied", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Settings_Uninstall_UnreadableTaskList_StillOffersUninstallWithoutRestore()
    {
        var (vm, _, notifications) = CreateSettings(ServiceState.Running);
        _uninstaller.GetImportedEntriesAsync().ThrowsAsync(new UnauthorizedAccessException());

        await vm.UninstallServiceCommand.ExecuteAsync(null);

        notifications.Received(1).ShowError("Could not read the task list", Arg.Any<string>());
        await _dialogs.Received(1).AskUninstallOptionsAsync(0);
    }

    [Fact]
    public async Task Settings_Uninstall_ServiceRemovalFails_ShowsError()
    {
        var (vm, _, notifications) = CreateSettings(ServiceState.Running);
        _uninstaller.GetImportedEntriesAsync().Returns([]);
        _dialogs.AskUninstallOptionsAsync(0).Returns(new UninstallOptions(false, false));
        _uninstaller.UninstallAsync(default!, default!, default).ReturnsForAnyArgs<Task<UninstallReport>>(_ => throw new InvalidOperationException("sc.exe delete failed"));

        await vm.UninstallServiceCommand.ExecuteAsync(null);

        notifications.Received(1).ShowError("Uninstall failed", "sc.exe delete failed");
        Assert.False(vm.IsBusy);
    }

    private (SettingsViewModel Vm, ISettingsService Settings, INotificationService Notifications) CreateSettings(ServiceState state)
    {
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(new AppSettings());
        var installer = Substitute.For<IServiceInstaller>();
        installer.GetState().Returns(state);
        _service.GetCredentialAccountsAsync().Returns([]);
        var notifications = Substitute.For<INotificationService>();
        var vm = new SettingsViewModel(settings, Substitute.For<IAppThemeService>(), installer, _uninstaller, _service,
            _dialogs, notifications, Substitute.For<IWizardService>(), Substitute.For<IElevationService>(), AppTestData.ElevatedSession);
        return (vm, settings, notifications);
    }
}
