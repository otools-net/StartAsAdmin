using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Parsing;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 2: which account the program runs as, and whether it is elevated.</summary>
public sealed partial class AccountStepViewModel : WizardStepViewModel
{
    private readonly IStartAsAdminService _service;

    [ObservableProperty]
    private string _password = string.Empty;

    public AccountStepViewModel(TaskDraft draft, IStartAsAdminService service)
    {
        Draft = draft;
        _service = service;
        Draft.PropertyChanged += (_, _) => NotifyDerivedProperties();
    }

    public override string Title => Strings.TaskWizard_AccountTitle;

    public override string Description =>
        Strings.TaskWizard_AccountDescription;

    public TaskDraft Draft { get; }

    public ObservableCollection<string> KnownAccounts { get; } = [];

    public bool IsCurrentUser
    {
        get => Draft.RunAs == RunAsAccount.CurrentUser;
        set => SetRunAs(value, RunAsAccount.CurrentUser);
    }

    public bool IsSpecificAccount
    {
        get => Draft.RunAs == RunAsAccount.SpecificAccount;
        set => SetRunAs(value, RunAsAccount.SpecificAccount);
    }

    public bool IsLocalSystem
    {
        get => Draft.RunAs == RunAsAccount.LocalSystem;
        set => SetRunAs(value, RunAsAccount.LocalSystem);
    }

    /// <summary>True when the chosen account has no stored password yet.</summary>
    public bool NeedsPassword => IsSpecificAccount && !string.IsNullOrWhiteSpace(Draft.AccountName) && !IsKnown(Draft.AccountName);

    public bool ShowCurrentUserElevationHint => IsCurrentUser && Draft.RunElevated;

    public override async Task OnEnteredAsync()
    {
        KnownAccounts.Clear();
        foreach (var account in await _service.GetCredentialAccountsAsync())
        {
            KnownAccounts.Add(AccountName.Shorten(account));
        }

        if (IsSpecificAccount && string.IsNullOrWhiteSpace(Draft.AccountName) && KnownAccounts.Count > 0)
        {
            Draft.AccountName = KnownAccounts[0];
        }

        NotifyDerivedProperties();
    }

    public override async Task<bool> ValidateAsync()
    {
        if (!IsSpecificAccount)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(Draft.AccountName))
        {
            return Fail(Strings.TaskWizard_AccountMissing);
        }

        if (!NeedsPassword)
        {
            return true;
        }

        if (string.IsNullOrEmpty(Password))
        {
            return Fail(UiText.Format(Strings.TaskWizard_PasswordMissing, Draft.AccountName));
        }

        await _service.SetCredentialAsync(Draft.AccountName.Trim(), Password);
        Password = string.Empty;
        KnownAccounts.Add(AccountName.Shorten(Draft.AccountName));
        NotifyDerivedProperties();
        return true;
    }

    private bool IsKnown(string accountName)
    {
        var key = AccountName.Parse(accountName).ToKey();
        return KnownAccounts.Any(known => AccountName.Parse(known).ToKey() == key);
    }

    private void SetRunAs(bool selected, RunAsAccount runAs)
    {
        if (selected)
        {
            Draft.RunAs = runAs;
        }
    }

    private void NotifyDerivedProperties()
    {
        OnPropertyChanged(nameof(IsCurrentUser));
        OnPropertyChanged(nameof(IsSpecificAccount));
        OnPropertyChanged(nameof(IsLocalSystem));
        OnPropertyChanged(nameof(NeedsPassword));
        OnPropertyChanged(nameof(ShowCurrentUserElevationHint));
    }
}
