using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>StartAsAdmin's own list of programs to start at logon.</summary>
public sealed partial class ManagedTasksViewModel(
    IStartAsAdminService service,
    IWizardService wizards,
    IDialogService dialogs,
    INotificationService notifications,
    AppSession session) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    [NotifyCanExecuteChangedFor(nameof(MoveToCommand))]
    private bool _isServiceAvailable = true;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    public ObservableCollection<ManagedTaskItemViewModel> Tasks { get; } = [];

    public bool CanEdit => session.IsElevated && IsServiceAvailable;

    public bool IsEmpty => Tasks.Count == 0;

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var tasks = await service.GetTasksAsync();
            Tasks.Clear();
            foreach (var task in tasks)
            {
                Tasks.Add(new ManagedTaskItemViewModel(task));
            }

            IsServiceAvailable = true;
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            IsServiceAvailable = ex is not ServiceUnavailableException;
            ErrorMessage = ServiceErrors.Describe(ex);
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    [RelayCommand]
    private async Task AddAsync()
    {
        if (wizards.ShowTaskEditor(null, null) is { } created)
        {
            notifications.ShowSuccess(Strings.Tasks_AddedTitle, UiText.Format(Strings.Tasks_AddedMessage, created.Name));
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task EditAsync(ManagedTaskItemViewModel item)
    {
        if (wizards.ShowTaskEditor(item.Task, null) is not null)
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(ManagedTaskItemViewModel item)
    {
        if (!await dialogs.ConfirmAsync(Strings.Tasks_DeleteTitle, UiText.Format(Strings.Tasks_DeleteMessage, item.Name), Strings.Common_Delete))
        {
            return;
        }

        await RunAsync(() => service.DeleteTaskAsync(item.Task.Id), Strings.Tasks_DeletedTitle, UiText.Format(Strings.Tasks_DeletedMessage, item.Name));
    }

    [RelayCommand]
    private Task ToggleEnabledAsync(ManagedTaskItemViewModel item) =>
        RunAsync(
            () => service.SaveTaskAsync(item.Task with { IsEnabled = !item.Task.IsEnabled }),
            item.Task.IsEnabled ? Strings.Tasks_DisabledTitle : Strings.Tasks_EnabledTitle,
            item.Name);

    [RelayCommand]
    private async Task TestRunAsync(ManagedTaskItemViewModel item)
    {
        try
        {
            var record = await service.TestRunAsync(item.Task.Id);
            if (record.Succeeded)
            {
                notifications.ShowSuccess(Strings.Tasks_StartedTitle, UiText.Format(Strings.Tasks_StartedMessage, item.Name, DurationFormatter.Format(record.StartDuration)));
            }
            else
            {
                notifications.ShowError(Strings.Tasks_DidNotStart, record.ErrorMessage ?? Strings.Common_UnknownError);
            }
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            notifications.ShowError(Strings.Tasks_DidNotStart, ServiceErrors.Describe(ex));
        }
    }

    [RelayCommand]
    private Task MoveUpAsync(ManagedTaskItemViewModel item) => MoveAsync(item, -1);

    [RelayCommand]
    private Task MoveDownAsync(ManagedTaskItemViewModel item) => MoveAsync(item, +1);

    private Task MoveAsync(ManagedTaskItemViewModel item, int direction) => MoveToAsync(item, Tasks.IndexOf(item) + direction);

    /// <summary>Drag and drop on the task list: puts the dragged task at its new position.</summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task MoveTo(ItemMove move) =>
        move.Item is ManagedTaskItemViewModel item ? MoveToAsync(item, move.NewIndex) : Task.CompletedTask;

    /// <summary>Moves <paramref name="item"/> to <paramref name="newIndex"/> and saves the new order of every task.</summary>
    private async Task MoveToAsync(ManagedTaskItemViewModel item, int newIndex)
    {
        var index = Tasks.IndexOf(item);
        if (index < 0 || newIndex < 0 || newIndex >= Tasks.Count || newIndex == index)
        {
            return;
        }

        // Show the new position at once; the reload after saving confirms it (or restores the old one on error).
        Tasks.Move(index, newIndex);
        var reordered = Tasks.Select(t => t.Task).ToList();
        await RunAsync(
            async () =>
            {
                for (var order = 0; order < reordered.Count; order++)
                {
                    await service.SaveTaskAsync(reordered[order] with { Order = order });
                }
            },
            successTitle: null,
            successMessage: null);
    }

    private async Task RunAsync(Func<Task> action, string? successTitle, string? successMessage)
    {
        try
        {
            await action();
            if (successTitle is not null)
            {
                notifications.ShowSuccess(successTitle, successMessage ?? string.Empty);
            }
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            notifications.ShowError(Strings.Tasks_CouldNotSave, ServiceErrors.Describe(ex));
        }

        await LoadAsync();
    }
}
