using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;

namespace Otools.Net.StartAsAdmin.App.Tests.Wizards;

public sealed class FirstRunWizardTests
{
    private readonly IElevationService _elevation = Substitute.For<IElevationService>();
    private readonly IServiceInstaller _installer = Substitute.For<IServiceInstaller>();
    private readonly IStartAsAdminService _service = Substitute.For<IStartAsAdminService>();
    private readonly IStartupCatalog _catalog = Substitute.For<IStartupCatalog>();
    private readonly ISettingsService _settings = Substitute.For<ISettingsService>();

    public FirstRunWizardTests()
    {
        _settings.Current.Returns(new AppSettings());
        _service.GetCredentialAccountsAsync().Returns([]);
        _catalog.GetAllAsync().Returns(new StartupCatalogResult([], []));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("ru", "ru")]
    public void WelcomeStep_SelectsTheSavedLanguage(string? saved, string? expectedCode)
    {
        _settings.Current.Returns(new AppSettings { Language = saved });

        Assert.Equal(expectedCode, new WelcomeStepViewModel(_settings, _elevation).Language.Code);
        _elevation.DidNotReceive().Restart(Arg.Any<StartAction>(), Arg.Any<string?>());
    }

    [Theory]
    [InlineData("es")]
    [InlineData(null)]
    public void WelcomeStep_ChoosingALanguage_SavesIt_AndRestartsIntoTheWizard(string? code)
    {
        _settings.Current.Returns(new AppSettings { Language = "ru" });
        var saved = new AppSettings { Language = "ru" };
        _settings.When(s => s.Update(Arg.Any<Func<AppSettings, AppSettings>>()))
            .Do(call => saved = call.Arg<Func<AppSettings, AppSettings>>()(saved));
        var step = new WelcomeStepViewModel(_settings, _elevation);

        step.Language = step.Languages.Single(o => o.Code == code);

        Assert.Equal(code, saved.Language);
        _elevation.Received(1).Restart(StartAction.FirstRunWizardWelcome, code);
    }

    [Fact]
    public void Wizard_StartsWithTheWelcomeStep() =>
        Assert.IsType<WelcomeStepViewModel>(
            new FirstRunWizardViewModel(_elevation, _installer, _service, _catalog, _settings, AppTestData.ElevatedSession).Steps[0]);

    [Fact]
    public async Task ElevationStep_NotElevated_BlocksAndOffersRestart()
    {
        _elevation.IsElevated.Returns(false);
        _elevation.RestartElevated(StartAction.FirstRunWizard).Returns(false);
        var step = new ElevationStepViewModel(_elevation);

        Assert.False(await step.ValidateAsync());
        step.RestartCommand.Execute(null);

        _elevation.Received(1).RestartElevated(StartAction.FirstRunWizard);
        Assert.Contains("cancelled", step.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InstallStep_RequiresRunningService()
    {
        _installer.GetState().Returns(ServiceState.NotInstalled, ServiceState.Running);
        var step = new InstallServiceStepViewModel(_installer);
        await step.OnEnteredAsync();
        Assert.False(await step.ValidateAsync());

        await step.InstallCommand.ExecuteAsync(null);

        await _installer.Received(1).InstallAsync(Arg.Any<CancellationToken>());
        Assert.True(step.IsRunning);
        Assert.True(await step.ValidateAsync());
    }

    [Fact]
    public async Task InstallStep_Failure_ShowsMessage()
    {
        _installer.GetState().Returns(ServiceState.NotInstalled);
        _installer.InstallAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("sc.exe create failed"));
        var step = new InstallServiceStepViewModel(_installer);

        await step.InstallCommand.ExecuteAsync(null);

        Assert.Equal("sc.exe create failed", step.ErrorMessage);
        Assert.False(step.IsInstalling);
    }

    [Fact]
    public async Task AdminAccountStep_DefaultsToElevatedAccountAndStoresPassword()
    {
        var step = new AdminAccountStepViewModel(_service, _settings, AppTestData.ElevatedSession);
        await step.OnEnteredAsync();
        Assert.Equal(@"PC\Admin", step.AccountName);

        Assert.False(await step.ValidateAsync());
        step.Password = "pw";
        Assert.True(await step.ValidateAsync());

        await _service.Received(1).SetCredentialAsync(@"PC\Admin", "pw");
        _settings.Received(1).Update(Arg.Any<Func<AppSettings, AppSettings>>());
    }

    [Fact]
    public async Task AdminAccountStep_AlreadyStored_AllowsEmptyPassword()
    {
        _service.GetCredentialAccountsAsync().Returns([@"pc\admin"]);
        var step = new AdminAccountStepViewModel(_service, _settings, AppTestData.ElevatedSession);
        await step.OnEnteredAsync();

        Assert.True(step.IsAlreadyStored);
        Assert.True(await step.ValidateAsync());
        await _service.DidNotReceiveWithAnyArgs().SetCredentialAsync(default!, default!);
    }

    [Fact]
    public async Task ImportStep_OffersOnlyEnabledDisableableEntries()
    {
        _catalog.GetAllAsync().Returns(new StartupCatalogResult(
        [
            AppTestData.Entry("Core Temp"),
            AppTestData.Entry("Off", enabled: false),
            AppTestData.Entry("Setup") with { CanDisable = false },
        ], []));
        var step = new ImportStepViewModel(_catalog);

        await step.OnEnteredAsync();

        Assert.Equal("Core Temp", Assert.Single(step.Candidates).Name);
        Assert.True(step.HasCandidates);
    }

    [Fact]
    public async Task ImportStep_CreatesStaggeredTasksAndDisablesOriginals()
    {
        var first = AppTestData.Entry("A");
        var second = AppTestData.Entry("B");
        _catalog.GetAllAsync().Returns(new StartupCatalogResult([first, second], []));
        var step = new ImportStepViewModel(_catalog);
        await step.OnEnteredAsync();
        foreach (var candidate in step.Candidates)
        {
            candidate.IsSelected = true;
        }

        var count = await step.ImportSelectedAsync(_service, @".\Admin");

        Assert.Equal(2, count);
        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Name == "A" && t.Delay == TimeSpan.Zero && t.AccountName == @".\Admin" && t.ImportedFrom == first));
        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Name == "B" && t.Delay == TimeSpan.FromSeconds(5) && t.Order == 1));
        await _catalog.Received(1).SetEnabledAsync(first, false);
        await _catalog.Received(1).SetEnabledAsync(second, false);
    }

    [Fact]
    public async Task Wizard_CompletesAndMarksFirstRunDone()
    {
        _elevation.IsElevated.Returns(true);
        _installer.GetState().Returns(ServiceState.Running);
        var wizard = new FirstRunWizardViewModel(_elevation, _installer, _service, _catalog, _settings, AppTestData.ElevatedSession);
        await wizard.StartAsync();
        wizard.AdminAccount.Password = "pw";

        while (!wizard.IsLastStep)
        {
            await wizard.NextCommand.ExecuteAsync(null);
            Assert.Null(wizard.CurrentStep.ErrorMessage);
        }

        await wizard.NextCommand.ExecuteAsync(null);

        Assert.Equal(7, wizard.Steps.Count);
        _settings.Received().Update(Arg.Any<Func<AppSettings, AppSettings>>());
    }

    [Fact]
    public async Task ResumeAfterElevation_StopsAtElevationStep()
    {
        _elevation.IsElevated.Returns(true);
        var wizard = new FirstRunWizardViewModel(_elevation, _installer, _service, _catalog, _settings, AppTestData.ElevatedSession);

        await wizard.ResumeAfterElevationAsync();

        Assert.IsType<ElevationStepViewModel>(wizard.CurrentStep);
    }
}
