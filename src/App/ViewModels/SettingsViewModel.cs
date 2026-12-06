using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Theme, language, logon notification, notification area, service installation, stored accounts and the About card.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settings;
    private readonly IAppThemeService _themes;
    private readonly IServiceInstaller _installer;
    private readonly IServiceUninstaller _uninstaller;
    private readonly IStartAsAdminService _service;
    private readonly IDialogService _dialogs;
    private readonly INotificationService _notifications;
    private readonly IWizardService _wizards;
    private readonly IElevationService _elevation;
    private readonly AppSession _session;

    [ObservableProperty]
    private AppThemePreference _theme;

    [ObservableProperty]
    private LanguageOption _language;

    /// <summary>Notification when StartAsAdmin starts the programs at logon (failures are always notified).</summary>
    [ObservableProperty]
    private bool _notifyAtLogon;

    /// <summary>Minimizing hides the window in the notification area.</summary>
    [ObservableProperty]
    private bool _minimizeToTray;

    /// <summary>Closing the window keeps StartAsAdmin running in the notification area.</summary>
    [ObservableProperty]
    private bool _closeToTray;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ServiceStateText), nameof(IsServiceInstalled), nameof(IsServiceRunning))]
    private ServiceState _serviceState = ServiceState.Unknown;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _newAccountName = string.Empty;

    [ObservableProperty]
    private string _newAccountPassword = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAccountFormVisible))]
    private bool _isAccountFormOpen;

    public SettingsViewModel(
        ISettingsService settings,
        IAppThemeService themes,
        IServiceInstaller installer,
        IServiceUninstaller uninstaller,
        IStartAsAdminService service,
        IDialogService dialogs,
        INotificationService notifications,
        IWizardService wizards,
        IElevationService elevation,
        AppSession session)
    {
        _settings = settings;
        _themes = themes;
        _installer = installer;
        _uninstaller = uninstaller;
        _service = service;
        _dialogs = dialogs;
        _notifications = notifications;
        _wizards = wizards;
        _elevation = elevation;
        _session = session;
        _theme = settings.Current.Theme;
        _notifyAtLogon = settings.Current.NotifyAtLogon;
        _minimizeToTray = settings.Current.MinimizeToTray;
        _closeToTray = settings.Current.CloseToTray;
        var savedLanguage = UiLanguages.Find(settings.Current.Language)?.Name;
        _language = Languages.First(option => option.Code == savedLanguage);
        _newAccountName = AccountName.Shorten(settings.Current.DefaultAdminAccount ?? string.Empty);
    }

    public IReadOnlyList<AppThemePreference> Themes { get; } = Enum.GetValues<AppThemePreference>();

    public IReadOnlyList<LanguageOption> Languages { get; } = LanguageOption.All();

    /// <summary>Stored accounts, in their short form (just the user name for accounts of this computer).</summary>
    public ObservableCollection<string> Accounts { get; } = [];

    public bool HasAccounts => Accounts.Count > 0;

    /// <summary>
    /// The name + password form: always shown while no account is stored (the first one is what most people need),
    /// otherwise only after "Add account" or "Change password", so the list does not look like a form to fill in.
    /// </summary>
    public bool IsAccountFormVisible => !HasAccounts || IsAccountFormOpen;

    public bool IsElevated => _session.IsElevated;

    public string InstallFolder => _installer.InstallFolder;

    public string AppVersion { get; } = Core.ProductVersion.Of(typeof(SettingsViewModel).Assembly);

    public bool IsServiceInstalled => ServiceState != ServiceState.NotInstalled;

    public bool IsServiceRunning => ServiceState == ServiceState.Running;

    public string ServiceStateText => ServiceState switch
    {
        ServiceState.NotInstalled => Strings.Settings_StateNotInstalled,
        ServiceState.Running => Strings.Settings_StateRunning,
        ServiceState.Stopped => Strings.Settings_StateStopped,
        ServiceState.Starting => Strings.Settings_StateStarting,
        ServiceState.Stopping => Strings.Settings_StateStopping,
        _ => Strings.Settings_StateUnknown,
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
                Accounts.Add(AccountName.Shorten(account));
            }
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            _notifications.ShowError(Strings.Settings_CouldNotReadAccounts, ServiceErrors.Describe(ex));
        }
        finally
        {
            OnPropertyChanged(nameof(HasAccounts));
            OnPropertyChanged(nameof(IsAccountFormVisible));
        }
    }

    /// <summary>Opens the account form empty, to store the password of another account.</summary>
    [RelayCommand]
    private void AddAccount()
    {
        NewAccountName = string.Empty;
        NewAccountPassword = string.Empty;
        IsAccountFormOpen = true;
    }

    /// <summary>Opens the account form for a stored account, to enter its new password.</summary>
    [RelayCommand]
    private void ChangePassword(string accountName)
    {
        NewAccountName = accountName;
        NewAccountPassword = string.Empty;
        IsAccountFormOpen = true;
    }

    [RelayCommand]
    private void CancelAccountForm()
    {
        NewAccountPassword = string.Empty;
        IsAccountFormOpen = false;
    }

    [RelayCommand]
    private Task InstallServiceAsync() =>
        RunServiceActionAsync(_installer.InstallAsync, Strings.Settings_ServiceInstalledTitle, Strings.Settings_ServiceInstalledMessage);

    [RelayCommand]
    private async Task UninstallServiceAsync()
    {
        var imported = await GetImportedEntriesAsync();
        var options = await _dialogs.AskUninstallOptionsAsync(imported.Count);
        if (options is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var report = await _uninstaller.UninstallAsync(options, imported, CancellationToken.None);
            _notifications.ShowSuccess(Strings.Settings_UninstalledTitle, UninstallSummary.Describe(report));
            if (report.Problems.Count > 0)
            {
                await _dialogs.ShowErrorAsync(Strings.Settings_CleanupFailed, string.Join(Environment.NewLine + Environment.NewLine, report.Problems));
            }
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex) || ex is System.ComponentModel.Win32Exception)
        {
            _notifications.ShowError(Strings.Settings_UninstallFailed, ServiceErrors.Describe(ex));
        }
        finally
        {
            IsBusy = false;
            await LoadAsync();
        }
    }

    /// <summary>An unreadable task list must not block uninstalling: it only means nothing can be restored.</summary>
    private async Task<IReadOnlyList<StartupEntry>> GetImportedEntriesAsync()
    {
        try
        {
            return await _uninstaller.GetImportedEntriesAsync();
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex) || ex is System.Text.Json.JsonException)
        {
            _notifications.ShowError(Strings.Settings_CouldNotReadTaskList, UiText.Format(Strings.Settings_CouldNotReadTaskListMessage, ServiceErrors.Describe(ex)));
            return [];
        }
    }

    [RelayCommand]
    private Task StartServiceAsync() => RunServiceActionAsync(_installer.StartAsync, Strings.Settings_ServiceStarted, string.Empty);

    [RelayCommand]
    private Task StopServiceAsync() => RunServiceActionAsync(_installer.StopAsync, Strings.Settings_ServiceStopped, string.Empty);

    [RelayCommand]
    private async Task SaveAccountAsync()
    {
        if (string.IsNullOrWhiteSpace(NewAccountName) || string.IsNullOrEmpty(NewAccountPassword))
        {
            _notifications.ShowError(Strings.Settings_AccountNotSaved, Strings.Settings_EnterAccountAndPassword);
            return;
        }

        try
        {
            await _service.SetCredentialAsync(NewAccountName.Trim(), NewAccountPassword);
            _settings.Update(s => s with { DefaultAdminAccount = NewAccountName.Trim() });
            NewAccountPassword = string.Empty;
            IsAccountFormOpen = false;
            _notifications.ShowSuccess(Strings.Settings_AccountSavedTitle, Strings.Settings_AccountSavedMessage);
            await LoadAsync();
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            _notifications.ShowError(Strings.Settings_AccountNotSaved, ServiceErrors.Describe(ex));
        }
    }

    [RelayCommand]
    private async Task RemoveAccountAsync(string accountName)
    {
        if (!await _dialogs.ConfirmAsync(Strings.Settings_RemoveAccountTitle, UiText.Format(Strings.Settings_RemoveAccountMessage, accountName), Strings.Settings_RemoveButton))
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
            _notifications.ShowError(Strings.Settings_CouldNotRemove, ServiceErrors.Describe(ex));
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

    partial void OnNotifyAtLogonChanged(bool value) => _settings.Update(s => s with { NotifyAtLogon = value });

    partial void OnMinimizeToTrayChanged(bool value) => _settings.Update(s => s with { MinimizeToTray = value });

    partial void OnCloseToTrayChanged(bool value) => _settings.Update(s => s with { CloseToTray = value });

    partial void OnLanguageChanged(LanguageOption value)
    {
        _settings.Update(s => s with { Language = value.Code });
        _ = OfferRestartAsync(value.Code);
    }

    /// <summary>Texts are read when windows are built, so the new language needs a restart.</summary>
    private async Task OfferRestartAsync(string? language)
    {
        if (await _dialogs.ConfirmAsync(Strings.Settings_RestartTitle, Strings.Settings_RestartMessage, Strings.Settings_RestartNow))
        {
            _elevation.Restart(StartAction.None, language);
        }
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
            _notifications.ShowError(Strings.Settings_ServiceActionFailed, ServiceErrors.Describe(ex));
        }
        finally
        {
            IsBusy = false;
            await LoadAsync();
        }
    }
}
