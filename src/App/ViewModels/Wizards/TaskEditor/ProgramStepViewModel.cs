using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 1: which program to start.</summary>
public sealed partial class ProgramStepViewModel(TaskDraft draft, IShellService shell) : WizardStepViewModel
{
    public override string Title => Strings.Common_Program;

    public override string Description =>
        Strings.TaskWizard_ProgramDescription;

    public TaskDraft Draft { get; } = draft;

    public override Task<bool> ValidateAsync()
    {
        if (string.IsNullOrWhiteSpace(Draft.ExecutablePath))
        {
            return Task.FromResult(Fail(Strings.TaskWizard_ProgramMissing));
        }

        var path = Draft.ExecutablePath.Trim().Trim('"');
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path))
        {
            return Task.FromResult(Fail(UiText.Format(Strings.TaskWizard_ProgramNotFound, path)));
        }

        if (string.IsNullOrWhiteSpace(Draft.Name))
        {
            Draft.Name = Path.GetFileNameWithoutExtension(path);
        }

        return Task.FromResult(true);
    }

    [RelayCommand]
    private void Browse()
    {
        var picked = shell.PickExecutable(Draft.ExecutablePath);
        if (picked is null)
        {
            return;
        }

        Draft.ExecutablePath = picked;
        if (string.IsNullOrWhiteSpace(Draft.Name))
        {
            Draft.Name = Path.GetFileNameWithoutExtension(picked);
        }
    }
}
