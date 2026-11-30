using NSubstitute;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.ViewModels;

public sealed class SettingsLanguageTests
{
    private readonly ISettingsService _settings = Substitute.For<ISettingsService>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();
    private readonly IElevationService _elevation = Substitute.For<IElevationService>();
    private AppSettings _saved = new();

    public SettingsLanguageTests()
    {
        _settings.When(s => s.Update(Arg.Any<Func<AppSettings, AppSettings>>()))
            .Do(call => _saved = call.Arg<Func<AppSettings, AppSettings>>()(_saved));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("es", "es")]
    [InlineData("ru-RU", "ru")]
    [InlineData("de", null)]
    public void SavedLanguage_IsSelectedInitially(string? saved, string? expectedCode)
    {
        _settings.Current.Returns(new AppSettings { Language = saved });

        Assert.Equal(expectedCode, Create().Language.Code);
    }

    [Fact]
    public void ChoosingALanguage_SavesIt_AndRestartsWhenTheUserAgrees()
    {
        _settings.Current.Returns(new AppSettings());
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var vm = Create();

        vm.Language = vm.Languages.Single(o => o.Code == "ru");

        Assert.Equal("ru", _saved.Language);
        _elevation.Received(1).Restart(StartAction.None, "ru");
    }

    [Fact]
    public void ChoosingALanguage_WithoutRestart_KeepsTheChoiceForNextTime()
    {
        _settings.Current.Returns(new AppSettings { Language = "es" });
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        var vm = Create();

        vm.Language = vm.Languages[0];

        Assert.Null(_saved.Language);
        _elevation.DidNotReceive().Restart(Arg.Any<StartAction>(), Arg.Any<string?>());
    }

    [Fact]
    public void ChoosingSameAsWindows_RestartsWithoutALanguage_SoWindowsDecides()
    {
        _settings.Current.Returns(new AppSettings { Language = "es" });
        _dialogs.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var vm = Create();

        vm.Language = vm.Languages[0];

        _elevation.Received(1).Restart(StartAction.None, null);
    }

    private SettingsViewModel Create() =>
        new(_settings, Substitute.For<IAppThemeService>(), Substitute.For<IServiceInstaller>(), Substitute.For<IServiceUninstaller>(),
            Substitute.For<IStartAsAdminService>(), _dialogs, Substitute.For<INotificationService>(), Substitute.For<IWizardService>(),
            _elevation, AppTestData.ElevatedSession);
}
