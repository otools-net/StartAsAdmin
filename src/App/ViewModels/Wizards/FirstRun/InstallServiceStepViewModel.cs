using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Localization;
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

    public override string Title => Strings.FirstRun_InstallTitle;

    public override string Description =>
        UiText.Format(Strings.FirstRun_InstallDescription, installer.InstallFolder);

    public bool IsRunning => State == ServiceState.Running;

    public string StateText => State switch
    {
        ServiceState.Running => Strings.FirstRun_StateRunning,
        ServiceState.NotInstalled => Strings.FirstRun_StateNotInstalled,
        ServiceState.Stopped => Strings.FirstRun_StateStopped,
        _ => Strings.FirstRun_StateChecking,
    };

    public override Task OnEnteredAsync()
    {
        State = installer.GetState();
        return Task.CompletedTask;
    }

    public override Task<bool> ValidateAsync() =>
        Task.FromResult(IsRunning || Fail(Strings.FirstRun_InstallRequired));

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
