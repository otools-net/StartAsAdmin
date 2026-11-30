using CommunityToolkit.Mvvm.Input;
using Otools.Net.StartAsAdmin.App.Services;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 1: which program to start.</summary>
public sealed partial class ProgramStepViewModel(TaskDraft draft, IShellService shell) : WizardStepViewModel
{
    public override string Title => "Program";

    public override string Description =>
        "Choose the program StartAsAdmin should start for you, for example C:\\Program Files\\Hardware Monitor\\Monitor.exe.";

    public TaskDraft Draft { get; } = draft;

    public override Task<bool> ValidateAsync()
    {
        if (string.IsNullOrWhiteSpace(Draft.ExecutablePath))
        {
            return Task.FromResult(Fail("Choose the program with Browse… or paste its full path."));
        }

        var path = Draft.ExecutablePath.Trim().Trim('"');
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path))
        {
            return Task.FromResult(Fail($"The file '{path}' does not exist. Check the path."));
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
