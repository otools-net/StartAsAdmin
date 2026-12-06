using NSubstitute;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.ViewModels;

public sealed class MainAndHelpViewModelTests
{
    [Theory]
    [InlineData(false, ServiceState.Running, true)]
    [InlineData(true, ServiceState.NotInstalled, true)]
    [InlineData(true, ServiceState.Running, false)]
    public void Main_SetupRequiredUntilWizardDoneAndServiceInstalled(bool firstRunCompleted, ServiceState state, bool expected)
    {
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(new AppSettings { FirstRunCompleted = firstRunCompleted });
        var installer = Substitute.For<IServiceInstaller>();
        installer.GetState().Returns(state);
        var vm = new MainWindowViewModel(AppTestData.ElevatedSession, Substitute.For<IElevationService>(), installer, settings,
            Substitute.For<IWizardService>(), Substitute.For<INotificationService>());

        vm.RefreshSetupState();

        Assert.Equal(expected, vm.IsSetupRequired);
    }

    [Fact]
    public void Main_DismissSetup_HidesBannerUntilNextRefresh()
    {
        var settings = Substitute.For<ISettingsService>();
        settings.Current.Returns(new AppSettings { FirstRunCompleted = false });
        var vm = new MainWindowViewModel(AppTestData.ElevatedSession, Substitute.For<IElevationService>(), Substitute.For<IServiceInstaller>(),
            settings, Substitute.For<IWizardService>(), Substitute.For<INotificationService>());
        vm.RefreshSetupState();

        vm.DismissSetupCommand.Execute(null);
        Assert.False(vm.IsSetupRequired);

        vm.RefreshSetupState();
        Assert.True(vm.IsSetupRequired);
    }

    [Fact]
    public void Main_TitleShowsTheVersionThatIsRunning()
    {
        var vm = new MainWindowViewModel(AppTestData.ReadOnlySession, Substitute.For<IElevationService>(), Substitute.For<IServiceInstaller>(),
            Substitute.For<ISettingsService>(), Substitute.For<IWizardService>(), Substitute.For<INotificationService>());

        Assert.Equal("StartAsAdmin " + Core.ProductVersion.Of(typeof(MainWindowViewModel).Assembly), vm.WindowTitle);
        Assert.Matches(@"^StartAsAdmin \d+\.\d+\.\d+", vm.WindowTitle);
    }

    [Fact]
    public void Main_ReadOnlyModeExplainsHowToEdit()
    {
        var vm = new MainWindowViewModel(AppTestData.ReadOnlySession, Substitute.For<IElevationService>(), Substitute.For<IServiceInstaller>(),
            Substitute.For<ISettingsService>(), Substitute.For<IWizardService>(), Substitute.For<INotificationService>());

        Assert.True(vm.IsReadOnly);
        Assert.Contains("restart", vm.ModeMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Main_CancelledElevation_ShowsError()
    {
        var elevation = Substitute.For<IElevationService>();
        elevation.RestartElevated(StartAction.None).Returns(false);
        var notifications = Substitute.For<INotificationService>();
        var vm = new MainWindowViewModel(AppTestData.ReadOnlySession, elevation, Substitute.For<IServiceInstaller>(),
            Substitute.For<ISettingsService>(), Substitute.For<IWizardService>(), notifications);

        vm.RestartElevatedCommand.Execute(null);

        notifications.Received(1).ShowError("Still read-only", Arg.Any<string>());
    }

    [Fact]
    public void Help_LoadsTopicsAndShowsBySlug()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "Otools.Tests", Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "01-getting-started.md"), "# Getting started\nHello");
            File.WriteAllText(Path.Combine(folder, "02-managed-tasks.md"), "# Managed tasks\nTasks");
            var vm = new HelpViewModel(new HelpLibrary(folder));

            vm.Load();
            Assert.Equal("Getting started", vm.SelectedTopic?.Title);
            Assert.Contains("Hello", vm.Content, StringComparison.Ordinal);

            Assert.True(vm.Show("managed-tasks"));
            Assert.Contains("Tasks", vm.Content, StringComparison.Ordinal);
            Assert.False(vm.Show("unknown"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void ServiceErrors_DescribesAccessDenied() =>
        Assert.Contains("administrator", ServiceErrors.Describe(new UnauthorizedAccessException()), StringComparison.Ordinal);

    [Fact]
    public void ServiceErrors_TreatsServiceProblemsAsExpected()
    {
        Assert.True(ServiceErrors.IsExpected(new ServiceUnavailableException()));
        Assert.True(ServiceErrors.IsExpected(new PipeCommandException()));
        Assert.False(ServiceErrors.IsExpected(new FormatException()));
    }
}
