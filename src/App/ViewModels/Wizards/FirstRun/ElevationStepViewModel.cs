using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Services;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>Makes sure the app runs with administrator rights before installing anything.</summary>
public sealed partial class ElevationStepViewModel(IElevationService elevation) : WizardStepViewModel
{
    public override string Title => "Administrator rights";

    public override string Description =>
        "Installing the service needs administrator rights once. Windows will ask for the Admin account's password.";

    public bool IsElevated => elevation.IsElevated;

    public override Task<bool> ValidateAsync() =>
        Task.FromResult(IsElevated || Fail("Click 'Restart as administrator' first. The wizard continues where you left off."));

    [RelayCommand]
    private void Restart()
    {
        if (!elevation.RestartElevated(StartAction.FirstRunWizard))
        {
            ErrorMessage = "The administrator prompt was cancelled. Try again when you are ready.";
        }
    }
}
