using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>Copies StartAsAdmin to Program Files and installs/starts the service.</summary>
public sealed partial class InstallServiceStepViewModel(IServiceInstaller installer) : WizardStepViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsRunning))]
    private ServiceState _state = ServiceState.Unknown;

    [ObservableProperty]
    private bool _isInstalling;

    public override string Title => "Install the service";

    public override string Description =>
        $"StartAsAdmin is copied to {installer.InstallFolder} (only administrators can change files there) and the service is set to start automatically.";

    public bool IsRunning => State == ServiceState.Running;

    public string StateText => State switch
    {
        ServiceState.Running => "The service is installed and running.",
        ServiceState.NotInstalled => "The service is not installed yet.",
        ServiceState.Stopped => "The service is installed but stopped.",
        _ => "Checking the service…",
    };

    public override Task OnEnteredAsync()
    {
        State = installer.GetState();
        return Task.CompletedTask;
    }

    public override Task<bool> ValidateAsync() =>
        Task.FromResult(IsRunning || Fail("Click 'Install service' and wait until it reports that it is running."));

    [RelayCommand]
    private async Task InstallAsync()
    {
        IsInstalling = true;
        ErrorMessage = null;
        try
        {
            await installer.InstallAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex) || ex is System.ComponentModel.Win32Exception)
        {
            ErrorMessage = ServiceErrors.Describe(ex);
        }
        finally
        {
            IsInstalling = false;
            State = installer.GetState();
        }
    }
}
