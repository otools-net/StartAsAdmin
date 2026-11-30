using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Ipc;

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
            notifications.ShowSuccess("Task added", $"'{created.Name}' will start at your next logon.");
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
        if (!await dialogs.ConfirmAsync("Delete task?", $"'{item.Name}' will no longer start at logon.", "Delete"))
        {
            return;
        }

        await RunAsync(() => service.DeleteTaskAsync(item.Task.Id), "Task deleted", $"'{item.Name}' was removed.");
    }

    [RelayCommand]
    private Task ToggleEnabledAsync(ManagedTaskItemViewModel item) =>
        RunAsync(
            () => service.SaveTaskAsync(item.Task with { IsEnabled = !item.Task.IsEnabled }),
            item.Task.IsEnabled ? "Task disabled" : "Task enabled",
            item.Name);

    [RelayCommand]
    private async Task TestRunAsync(ManagedTaskItemViewModel item)
    {
        try
        {
            var record = await service.TestRunAsync(item.Task.Id);
            if (record.Succeeded)
            {
                notifications.ShowSuccess("Started", $"'{item.Name}' was ready after {DurationFormatter.Format(record.StartDuration)}, without a UAC prompt.");
            }
            else
            {
                notifications.ShowError("Did not start", record.ErrorMessage ?? "Unknown error");
            }
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            notifications.ShowError("Did not start", ServiceErrors.Describe(ex));
        }
    }

    [RelayCommand]
    private Task MoveUpAsync(ManagedTaskItemViewModel item) => MoveAsync(item, -1);

    [RelayCommand]
    private Task MoveDownAsync(ManagedTaskItemViewModel item) => MoveAsync(item, +1);

    private async Task MoveAsync(ManagedTaskItemViewModel item, int direction)
    {
        var index = Tasks.IndexOf(item);
        var otherIndex = index + direction;
        if (index < 0 || otherIndex < 0 || otherIndex >= Tasks.Count)
        {
            return;
        }

        var reordered = Tasks.Select(t => t.Task).ToList();
        (reordered[index], reordered[otherIndex]) = (reordered[otherIndex], reordered[index]);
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
            notifications.ShowError("Could not save", ServiceErrors.Describe(ex));
        }

        await LoadAsync();
    }
}
