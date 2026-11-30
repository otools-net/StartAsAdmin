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
        var vm = new SettingsViewModel(settings, themes, Substitute.For<IServiceInstaller>(), _service,
            Substitute.For<IDialogService>(), Substitute.For<INotificationService>(), Substitute.For<IWizardService>(), AppTestData.ElevatedSession);

        vm.Theme = AppThemePreference.Dark;

        themes.Received(1).Apply(AppThemePreference.Dark);
        settings.Received(1).Update(Arg.Any<Func<AppSettings, AppSettings>>());
    }

    private (SettingsViewModel Vm, ISettingsService Settings, INotificationService Notifications) CreateSettings(ServiceState state)
    {
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(new AppSettings());
        var installer = Substitute.For<IServiceInstaller>();
        installer.GetState().Returns(state);
        _service.GetCredentialAccountsAsync().Returns([]);
        var notifications = Substitute.For<INotificationService>();
        var vm = new SettingsViewModel(settings, Substitute.For<IAppThemeService>(), installer, _service,
            Substitute.For<IDialogService>(), notifications, Substitute.For<IWizardService>(), AppTestData.ElevatedSession);
        return (vm, settings, notifications);
    }
}
