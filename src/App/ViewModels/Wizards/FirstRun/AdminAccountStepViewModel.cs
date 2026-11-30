using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Ipc;
using AccountNameParser = Otools.Net.StartAsAdmin.Core.Parsing.AccountName;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>Stores the Admin account's password in the service (verified first).</summary>
public sealed partial class AdminAccountStepViewModel : WizardStepViewModel
{
    private readonly IStartAsAdminService _service;
    private readonly ISettingsService _settings;
    private IReadOnlyList<string> _knownAccounts = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAlreadyStored))]
    private string _accountName;

    [ObservableProperty]
    private string _password = string.Empty;

    public AdminAccountStepViewModel(IStartAsAdminService service, ISettingsService settings, AppSession session)
    {
        _service = service;
        _settings = settings;
        _accountName = AccountNameParser.Shorten(settings.Current.DefaultAdminAccount ?? (session.IsElevated ? session.ProcessAccountName : "Admin"));
    }

    public override string Title => Strings.Step_AdminAccount;

    public override string Description =>
        Strings.FirstRun_AdminAccountDescription;

    public bool IsAlreadyStored =>
        !string.IsNullOrWhiteSpace(AccountName)
        && _knownAccounts.Any(k => AccountNameParser.Parse(k).ToKey() == AccountNameParser.Parse(AccountName).ToKey());

    public override async Task OnEnteredAsync()
    {
        _knownAccounts = await _service.GetCredentialAccountsAsync();
        OnPropertyChanged(nameof(IsAlreadyStored));
    }

    public override async Task<bool> ValidateAsync()
    {
        if (string.IsNullOrWhiteSpace(AccountName))
        {
            return Fail(Strings.FirstRun_AdminAccountMissing);
        }

        if (IsAlreadyStored && string.IsNullOrEmpty(Password))
        {
            RememberAccount();
            return true;
        }

        if (string.IsNullOrEmpty(Password))
        {
            return Fail(Strings.FirstRun_AdminPasswordMissing);
        }

        await _service.SetCredentialAsync(AccountName.Trim(), Password);
        Password = string.Empty;
        RememberAccount();
        return true;
    }

    private void RememberAccount() => _settings.Update(s => s with { DefaultAdminAccount = AccountName.Trim() });
}
