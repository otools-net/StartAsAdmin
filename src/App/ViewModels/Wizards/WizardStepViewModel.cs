using CommunityToolkit.Mvvm.ComponentModel;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards;

/// <summary>One page of a wizard. Each step validates itself before the wizard moves on.</summary>
public abstract partial class WizardStepViewModel : ObservableObject
{
    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _isActive;

    [ObservableProperty]
    private bool _isCompleted;

    /// <summary>Short title shown in the step list.</summary>
    public abstract string Title { get; }

    /// <summary>One or two sentences explaining what this step is for.</summary>
    public abstract string Description { get; }

    /// <summary>1-based position, set by the wizard.</summary>
    public int Number { get; internal set; }

    /// <summary>Called every time the step becomes the current one.</summary>
    public virtual Task OnEnteredAsync() => Task.CompletedTask;

    /// <summary>Returns false (and sets <see cref="ErrorMessage"/>) to stay on this step.</summary>
    public virtual Task<bool> ValidateAsync() => Task.FromResult(true);

    protected bool Fail(string message)
    {
        ErrorMessage = message;
        return false;
    }
}
