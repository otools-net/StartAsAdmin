using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>Guided setup: language → elevation → service → admin account → import → done.</summary>
public sealed class FirstRunWizardViewModel : WizardViewModel
{
    private readonly IStartAsAdminService _service;
    private readonly ISettingsService _settings;

    public FirstRunWizardViewModel(
        IElevationService elevation,
        IServiceInstaller installer,
        IStartAsAdminService service,
        IStartupCatalog catalog,
        ISettingsService settings,
        AppSession session)
        : base(
        [
            new WelcomeStepViewModel(settings, elevation),
            InfoStepViewModel.HowItWorks(),
            new ElevationStepViewModel(elevation),
            new InstallServiceStepViewModel(installer),
            new AdminAccountStepViewModel(service, settings, session),
            new ImportStepViewModel(catalog),
            InfoStepViewModel.Done(),
        ])
    {
        _service = service;
        _settings = settings;
    }

    public override string Title => Strings.FirstRun_Title;

    /// <summary>Number of startup entries moved into StartAsAdmin.</summary>
    public int ImportedCount { get; private set; }

    public AdminAccountStepViewModel AdminAccount => Steps.OfType<AdminAccountStepViewModel>().Single();

    public ImportStepViewModel Import => Steps.OfType<ImportStepViewModel>().Single();

    /// <summary>Jumps straight to the elevation step (used after the elevated restart).</summary>
    public async Task ResumeAfterElevationAsync()
    {
        await StartAsync();
        while (CurrentStep is not ElevationStepViewModel && !IsLastStep)
        {
            await NextCommand.ExecuteAsync(null);
        }
    }

    protected override async Task<bool> FinishAsync()
    {
        ImportedCount = await Import.ImportSelectedAsync(_service, AdminAccount.AccountName.Trim());
        _settings.Update(s => s with { FirstRunCompleted = true });
        return true;
    }
}
