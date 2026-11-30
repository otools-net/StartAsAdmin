using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Theme, service installation and stored accounts.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settings;
    private readonly IAppThemeService _themes;
    private readonly IServiceInstaller _installer;
    private readonly IStartAsAdminService _service;
    private readonly IDialogService _dialogs;
    private readonly INotificationService _notifications;
    private readonly IWizardService _wizards;
    private readonly AppSession _session;

    [ObservableProperty]
    private AppThemePreference _theme;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ServiceStateText), nameof(IsServiceInstalled), nameof(IsServiceRunning))]
    private ServiceState _serviceState = ServiceState.Unknown;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _newAccountName = string.Empty;

    [ObservableProperty]
    private string _newAccountPassword = string.Empty;

    public SettingsViewModel(
        ISettingsService settings,
        IAppThemeService themes,
        IServiceInstaller installer,
        IStartAsAdminService service,
        IDialogService dialogs,
        INotificationService notifications,
        IWizardService wizards,
        AppSession session)
    {
        _settings = settings;
        _themes = themes;
        _installer = installer;
        _service = service;
        _dialogs = dialogs;
        _notifications = notifications;
        _wizards = wizards;
        _session = session;
        _theme = settings.Current.Theme;
        _newAccountName = settings.Current.DefaultAdminAccount ?? string.Empty;
    }

    public IReadOnlyList<AppThemePreference> Themes { get; } = Enum.GetValues<AppThemePreference>();

    public ObservableCollection<string> Accounts { get; } = [];

    public bool IsElevated => _session.IsElevated;

    public string InstallFolder => _installer.InstallFolder;

    public string AppVersion { get; } = typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public bool IsServiceInstalled => ServiceState != ServiceState.NotInstalled;

    public bool IsServiceRunning => ServiceState == ServiceState.Running;

    public string ServiceStateText => ServiceState switch
    {
        ServiceState.NotInstalled => "Not installed",
        ServiceState.Running => "Running",
        ServiceState.Stopped => "Stopped",
        ServiceState.Starting => "Starting…",
        ServiceState.Stopping => "Stopping…",
        _ => "Unknown",
    };

    [RelayCommand]
    public async Task LoadAsync()
    {
        ServiceState = _installer.GetState();
        Accounts.Clear();
        if (!IsServiceRunning)
        {
            return;
        }

        try
        {
            foreach (var account in await _service.GetCredentialAccountsAsync())
            {
                Accounts.Add(account);
            }
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            _notifications.ShowError("Could not read accounts", ServiceErrors.Describe(ex));
        }
    }

    [RelayCommand]
    private Task InstallServiceAsync() =>
        RunServiceActionAsync(_installer.InstallAsync, "Service installed", "StartAsAdmin will now start your tasks at every logon.");

    [RelayCommand]
    private async Task UninstallServiceAsync()
    {
        if (await _dialogs.ConfirmAsync("Uninstall the service?", "Managed tasks will no longer start at logon. Your task list is kept.", "Uninstall"))
        {
            await RunServiceActionAsync(_installer.UninstallAsync, "Service removed", "Tasks will not start at logon any more.");
        }
    }

    [RelayCommand]
    private Task StartServiceAsync() => RunServiceActionAsync(_installer.StartAsync, "Service started", string.Empty);

    [RelayCommand]
    private Task StopServiceAsync() => RunServiceActionAsync(_installer.StopAsync, "Service stopped", string.Empty);

    [RelayCommand]
    private async Task SaveAccountAsync()
    {
        if (string.IsNullOrWhiteSpace(NewAccountName) || string.IsNullOrEmpty(NewAccountPassword))
        {
            _notifications.ShowError("Account not saved", "Enter the account name and its password.");
            return;
        }

        try
        {
            await _service.SetCredentialAsync(NewAccountName.Trim(), NewAccountPassword);
            _settings.Update(s => s with { DefaultAdminAccount = NewAccountName.Trim() });
            NewAccountPassword = string.Empty;
            _notifications.ShowSuccess("Account saved", "The password was verified and stored encrypted by the service.");
            await LoadAsync();
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            _notifications.ShowError("Account not saved", ServiceErrors.Describe(ex));
        }
    }

    [RelayCommand]
    private async Task RemoveAccountAsync(string accountName)
    {
        if (!await _dialogs.ConfirmAsync("Remove account?", $"Tasks that run as '{accountName}' will fail until it is added again.", "Remove"))
        {
            return;
        }

        try
        {
            await _service.RemoveCredentialAsync(accountName);
            await LoadAsync();
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            _notifications.ShowError("Could not remove", ServiceErrors.Describe(ex));
        }
    }

    [RelayCommand]
    private async Task RunFirstRunWizardAsync()
    {
        _wizards.ShowFirstRun();
        await LoadAsync();
    }

    partial void OnThemeChanged(AppThemePreference value)
    {
        _themes.Apply(value);
        _settings.Update(s => s with { Theme = value });
    }

    private async Task RunServiceActionAsync(Func<CancellationToken, Task> action, string successTitle, string successMessage)
    {
        IsBusy = true;
        try
        {
            await action(CancellationToken.None);
            _notifications.ShowSuccess(successTitle, successMessage);
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex) || ex is System.ComponentModel.Win32Exception)
        {
            _notifications.ShowError("Service action failed", ServiceErrors.Describe(ex));
        }
        finally
        {
            IsBusy = false;
            await LoadAsync();
        }
    }
}
