using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>
/// First step: what StartAsAdmin does, and the UI language. Texts are read when windows are built, so choosing
/// a language saves it and restarts the app straight back into this step (nothing has been done yet to lose).
/// </summary>
public sealed partial class WelcomeStepViewModel : WizardStepViewModel
{
    private readonly ISettingsService _settings;
    private readonly IElevationService _elevation;

    [ObservableProperty]
    private LanguageOption _language;

    public WelcomeStepViewModel(ISettingsService settings, IElevationService elevation)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _elevation = elevation;
        var savedLanguage = UiLanguages.Find(settings.Current.Language)?.Name;
        _language = Languages.First(option => option.Code == savedLanguage);
    }

    public override string Title => Strings.FirstRun_WelcomeTitle;

    public override string Description => Strings.FirstRun_WelcomeDescription;

    public IReadOnlyList<string> Paragraphs { get; } = [Strings.FirstRun_Welcome1, Strings.FirstRun_Welcome2, Strings.FirstRun_Welcome3];

    public IReadOnlyList<LanguageOption> Languages { get; } = LanguageOption.All();

    partial void OnLanguageChanged(LanguageOption value)
    {
        _settings.Update(s => s with { Language = value.Code });
        _elevation.Restart(StartAction.FirstRunWizardWelcome, value.Code);
    }
}
