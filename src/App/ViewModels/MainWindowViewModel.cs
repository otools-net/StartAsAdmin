using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Window-level state: elevation banner and the "finish setup" hint.</summary>
public sealed partial class MainWindowViewModel(
    AppSession session,
    IElevationService elevation,
    IServiceInstaller installer,
    ISettingsService settings,
    IWizardService wizards,
    INotificationService notifications) : ObservableObject
{
    [ObservableProperty]
    private bool _isSetupRequired;

    public bool IsElevated => session.IsElevated;

    public bool IsReadOnly => !session.IsElevated;

    public string ModeTitle => session.IsElevated ? "Administrator mode" : "Read-only mode";

    public string ModeMessage => session.IsElevated
        ? $"Running as {session.ProcessAccountName}. You can change startup entries and managed tasks."
        : "You can look around. To change anything, restart StartAsAdmin as administrator (asks for the admin password once).";

    /// <summary>Recomputes whether the service still needs to be installed or the wizard finished.</summary>
    public void RefreshSetupState() =>
        IsSetupRequired = !settings.Current.FirstRunCompleted || installer.GetState() == ServiceState.NotInstalled;

    [RelayCommand]
    private void RestartElevated()
    {
        if (!elevation.RestartElevated(StartAction.None))
        {
            notifications.ShowError("Still read-only", "The administrator prompt was cancelled.");
        }
    }

    /// <summary>Hides the "finish setup" banner until the next refresh (it comes back while setup is unfinished).</summary>
    [RelayCommand]
    private void DismissSetup() => IsSetupRequired = false;

    [RelayCommand]
    private void RunSetup()
    {
        wizards.ShowFirstRun();
        RefreshSetupState();
    }
}
