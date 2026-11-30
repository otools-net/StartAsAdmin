using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Lists and manages the startup entries Windows already knows about.</summary>
public sealed partial class StartupEntriesViewModel(
    IStartupCatalog catalog,
    IDialogService dialogs,
    INotificationService notifications,
    IShellService shell,
    IWizardService wizards,
    AppSession session) : ObservableObject
{
    private List<StartupEntryItemViewModel> _allEntries = [];

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private StartupSourceFilter _sourceFilter = StartupSourceFilter.All;

    [ObservableProperty]
    private string? _readErrors;

    public ObservableCollection<StartupEntryItemViewModel> VisibleEntries { get; } = [];

    public IReadOnlyList<StartupSourceFilter> SourceFilters { get; } = Enum.GetValues<StartupSourceFilter>();

    public bool IsReadOnly => !session.IsElevated;

    /// <summary>Creating a managed task needs the elevated app (the service only accepts admins).</summary>
    public bool CanMoveToStartAsAdmin => session.IsElevated;

    public string Summary => UiText.Format(
        Strings.Entries_Summary,
        PluralText.Format(Strings.Entries_SummaryCount, _allEntries.Count),
        PluralText.Format(Strings.Entries_SummaryEnabled, _allEntries.Count(e => e.IsEnabled)));

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var result = await catalog.GetAllAsync();
            _allEntries = result.Entries.Select(CreateItem).ToList();
            ReadErrors = result.Errors.Count == 0 ? null : string.Join(Environment.NewLine, result.Errors);
            ApplyFilter();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(StartupEntryItemViewModel item)
    {
        var confirmed = await dialogs.ConfirmAsync(
            Strings.Entries_DeleteTitle,
            UiText.Format(Strings.Entries_DeleteMessage, item.Name),
            Strings.Common_Delete);
        if (!confirmed)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var backup = await catalog.DeleteAsync(item.Entry);
            notifications.ShowSuccess(Strings.Entries_DeletedTitle, UiText.Format(Strings.Entries_DeletedMessage, backup));
            await LoadAsync();
        });
    }

    [RelayCommand]
    private void OpenLocation(StartupEntryItemViewModel item) =>
        shell.ShowInExplorer(item.Entry.FilePath ?? item.Entry.Location);

    [RelayCommand]
    private async Task MoveToStartAsAdminAsync(StartupEntryItemViewModel item)
    {
        var created = wizards.ShowTaskEditor(null, item.Entry);
        if (created is not null)
        {
            notifications.ShowSuccess(Strings.Entries_MovedTitle, UiText.Format(Strings.Entries_MovedMessage, created.Name));
            await LoadAsync();
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSourceFilterChanged(StartupSourceFilter value) => ApplyFilter();

    private StartupEntryItemViewModel CreateItem(StartupEntry entry) =>
        new(entry, session.IsElevated || !entry.RequiresElevation, ToggleAsync);

    private async Task ToggleAsync(StartupEntryItemViewModel item, bool enabled)
    {
        try
        {
            await catalog.SetEnabledAsync(item.Entry, enabled);
            OnPropertyChanged(nameof(Summary));
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex) || ex is System.Security.SecurityException)
        {
            item.RevertIsEnabled(!enabled);
            notifications.ShowError(Strings.Entries_CouldNotChange, ServiceErrors.Describe(ex));
        }
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex) || ex is System.Security.SecurityException)
        {
            notifications.ShowError(Strings.Common_SomethingWentWrong, ServiceErrors.Describe(ex));
        }
    }

    private void ApplyFilter()
    {
        VisibleEntries.Clear();
        foreach (var item in _allEntries.Where(Matches))
        {
            VisibleEntries.Add(item);
        }

        OnPropertyChanged(nameof(Summary));
    }

    private bool Matches(StartupEntryItemViewModel item) =>
        MatchesSource(item.Entry.Source)
        && (string.IsNullOrWhiteSpace(SearchText)
            || item.Name.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase)
            || item.Command.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase));

    private bool MatchesSource(StartupSourceKind source) => SourceFilter switch
    {
        StartupSourceFilter.Registry => source == StartupSourceKind.Registry,
        StartupSourceFilter.StartupFolder => source == StartupSourceKind.StartupFolder,
        StartupSourceFilter.ScheduledTask => source == StartupSourceKind.ScheduledTask,
        _ => true,
    };
}
