using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards;

/// <summary>Step-by-step flow with Back / Next / Finish and per-step validation.</summary>
public abstract partial class WizardViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentStep), nameof(CanGoBack), nameof(IsLastStep), nameof(NextText), nameof(ProgressText))]
    private int _currentIndex;

    [ObservableProperty]
    private bool _isBusy;

    protected WizardViewModel(IEnumerable<WizardStepViewModel> steps)
    {
        Steps = new ObservableCollection<WizardStepViewModel>(steps);
        for (var i = 0; i < Steps.Count; i++)
        {
            Steps[i].Number = i + 1;
        }
    }

    /// <summary>Raised with true when finished, false when cancelled.</summary>
    public event EventHandler<bool>? CloseRequested;

    public abstract string Title { get; }

    public ObservableCollection<WizardStepViewModel> Steps { get; }

    public WizardStepViewModel CurrentStep => Steps[CurrentIndex];

    public bool CanGoBack => CurrentIndex > 0;

    public bool IsLastStep => CurrentIndex == Steps.Count - 1;

    public string NextText => IsLastStep ? FinishText : Strings.Wizard_Next;

    public string ProgressText => UiText.Format(Strings.Wizard_Progress, CurrentIndex + 1, Steps.Count);

    protected virtual string FinishText => Strings.Wizard_Finish;

    /// <summary>Activates the first step. Call once when the window opens.</summary>
    public Task StartAsync() => GoToAsync(0);

    [RelayCommand]
    private async Task NextAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await AdvanceAsync();
        }
        catch (Exception ex) when (ServiceErrors.IsExpected(ex))
        {
            CurrentStep.ErrorMessage = ServiceErrors.Describe(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task BackAsync()
    {
        if (CanGoBack && !IsBusy)
        {
            await GoToAsync(CurrentIndex - 1);
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    /// <summary>Runs after the last step validated. Return false to stay open.</summary>
    protected abstract Task<bool> FinishAsync();

    private async Task AdvanceAsync()
    {
        CurrentStep.ErrorMessage = null;
        if (!await CurrentStep.ValidateAsync())
        {
            return;
        }

        if (!IsLastStep)
        {
            await GoToAsync(CurrentIndex + 1);
            return;
        }

        if (await FinishAsync())
        {
            CloseRequested?.Invoke(this, true);
        }
    }

#if DEBUG
    /// <summary>Debug-only (screenshots): shows a step without validating the ones before it.</summary>
    internal Task ShowStepForPreviewAsync(int index) => GoToAsync(index);
#endif

    private async Task GoToAsync(int index)
    {
        CurrentStep.IsActive = false;
        for (var i = 0; i < Steps.Count; i++)
        {
            Steps[i].IsCompleted = i < index;
        }

        CurrentIndex = index;
        CurrentStep.IsActive = true;
        CurrentStep.ErrorMessage = null;
        await CurrentStep.OnEnteredAsync();
    }
}
