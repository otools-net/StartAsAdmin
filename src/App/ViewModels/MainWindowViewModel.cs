using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Localization;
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

    /// <summary>"StartAsAdmin 0.2.1": the product name (a brand, not translated) and the version that is running.</summary>
    public string WindowTitle { get; } = "StartAsAdmin " + Core.ProductVersion.Of(typeof(MainWindowViewModel).Assembly);

    public bool IsElevated => session.IsElevated;

    public bool IsReadOnly => !session.IsElevated;

    public string ModeTitle => session.IsElevated ? Strings.Main_ModeAdminTitle : Strings.Main_ModeReadOnlyTitle;

    public string ModeMessage => session.IsElevated
        ? UiText.Format(Strings.Main_ModeAdminMessage, session.ProcessAccountName)
        : Strings.Main_ModeReadOnlyMessage;

    /// <summary>
    /// Shown in administrator mode when the environment could have loaded foreign code into this process
    /// (see <see cref="RiskyEnvironment"/>). Null when there is nothing to report.
    /// </summary>
    public string? EnvironmentWarning =>
        session.IsElevated && session.RiskyEnvironmentVariables is { Count: > 0 } names
            ? UiText.Format(Strings.Main_EnvironmentWarning, string.Join(", ", names))
            : null;

    /// <summary>Recomputes whether the service still needs to be installed or the wizard finished.</summary>
    public void RefreshSetupState() =>
        IsSetupRequired = !settings.Current.FirstRunCompleted || installer.GetState() == ServiceState.NotInstalled;

    [RelayCommand]
    private void RestartElevated()
    {
        if (!elevation.RestartElevated(StartAction.None))
        {
            notifications.ShowError(Strings.Main_StillReadOnly, Strings.Common_PromptCancelled);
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
