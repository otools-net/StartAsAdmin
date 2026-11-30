using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>One row of the startup entries list.</summary>
public sealed partial class StartupEntryItemViewModel : ObservableObject
{
    private readonly Func<StartupEntryItemViewModel, bool, Task> _onToggled;
    private bool _suppressToggle;

    [ObservableProperty]
    private bool _isEnabled;

    public StartupEntryItemViewModel(StartupEntry entry, bool canModify, Func<StartupEntryItemViewModel, bool, Task> onToggled)
    {
        Entry = entry;
        CanModify = canModify;
        _onToggled = onToggled;
        _isEnabled = entry.IsEnabled;
    }

    public StartupEntry Entry { get; }

    /// <summary>False when the entry needs administrator rights and the app is read-only.</summary>
    public bool CanModify { get; }

    public bool CanToggle => CanModify && Entry.CanDisable;

    public string Name => Entry.Name;

    public string Command => Entry.Command;

    public string SourceText => Entry.Source switch
    {
        StartupSourceKind.Registry => Entry.Is32Bit ? Strings.Entries_SourceRegistry32 : Strings.Entries_SourceRegistry,
        StartupSourceKind.StartupFolder => Strings.Entries_SourceStartupFolder,
        _ => Strings.Entries_SourceTaskScheduler,
    };

    public string ScopeText => Entry.Scope == StartupScope.AllUsers ? Strings.Entries_ScopeAllUsers : Strings.Entries_ScopeThisUser;

    public string Location => Entry.Location;

    /// <summary>Sets the switch without triggering a change (used to revert after an error).</summary>
    public void RevertIsEnabled(bool value)
    {
        _suppressToggle = true;
        IsEnabled = value;
        _suppressToggle = false;
    }

    partial void OnIsEnabledChanged(bool value)
    {
        if (!_suppressToggle)
        {
            _ = _onToggled(this, value);
        }
    }
}
