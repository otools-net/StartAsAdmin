using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Validation;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 4: delay after logon.</summary>
public sealed class TimingStepViewModel(TaskDraft draft) : WizardStepViewModel
{
    public override string Title => Strings.TaskWizard_TimingTitle;

    public override string Description =>
        Strings.TaskWizard_TimingDescription;

    public TaskDraft Draft { get; } = draft;

    public double MaxDelaySeconds { get; } = ManagedTaskValidator.MaxDelay.TotalSeconds;

    public override Task<bool> ValidateAsync()
    {
        var isInRange = Draft.DelaySeconds >= 0 && Draft.DelaySeconds <= MaxDelaySeconds;
        return Task.FromResult(isInRange || Fail(UiText.Format(Strings.TaskWizard_DelayOutOfRange, MaxDelaySeconds)));
    }
}
