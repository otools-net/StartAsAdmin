using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>Makes sure the app runs with administrator rights before installing anything.</summary>
public sealed partial class ElevationStepViewModel(IElevationService elevation) : WizardStepViewModel
{
    public override string Title => Strings.FirstRun_ElevationTitle;

    public override string Description =>
        Strings.FirstRun_ElevationDescription;

    public bool IsElevated => elevation.IsElevated;

    public override Task<bool> ValidateAsync() =>
        Task.FromResult(IsElevated || Fail(Strings.FirstRun_ElevationRequired));

    [RelayCommand]
    private void Restart()
    {
        if (!elevation.RestartElevated(StartAction.FirstRunWizard))
        {
            ErrorMessage = Strings.FirstRun_ElevationCancelled;
        }
    }
}
