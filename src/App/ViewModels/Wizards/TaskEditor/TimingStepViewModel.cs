using Otools.Net.StartAsAdmin.Core.Validation;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 4: delay after logon.</summary>
public sealed class TimingStepViewModel(TaskDraft draft) : WizardStepViewModel
{
    public override string Title => "Timing";

    public override string Description =>
        "0 starts the program as soon as you sign in. Add a delay for programs you do not need right away; they start later and make logon feel faster.";

    public TaskDraft Draft { get; } = draft;

    public double MaxDelaySeconds { get; } = ManagedTaskValidator.MaxDelay.TotalSeconds;

    public override Task<bool> ValidateAsync()
    {
        var isInRange = Draft.DelaySeconds >= 0 && Draft.DelaySeconds <= MaxDelaySeconds;
        return Task.FromResult(isInRange || Fail($"The delay must be between 0 and {MaxDelaySeconds:0} seconds."));
    }
}
