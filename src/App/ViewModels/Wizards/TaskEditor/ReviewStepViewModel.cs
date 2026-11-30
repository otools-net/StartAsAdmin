using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Validation;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 5: summary, safety check and optional test run.</summary>
public sealed partial class ReviewStepViewModel(TaskDraft draft, IStartAsAdminService service) : WizardStepViewModel
{
    [ObservableProperty]
    private bool _isUntrusted;

    [ObservableProperty]
    private bool _testRunAfterSave = true;

    public override string Title => "Review";

    public override string Description => "Check the settings. Finish saves the task; it starts at your next logon.";

    public TaskDraft Draft { get; } = draft;

    public ObservableCollection<string> SummaryLines { get; } = [];

    public ObservableCollection<string> TrustIssues { get; } = [];

    public override async Task OnEnteredAsync()
    {
        BuildSummary(Draft.ToTask());
        var report = await service.CheckExecutableAsync(Draft.ToTask().ExecutablePath);
        TrustIssues.Clear();
        foreach (var issue in report.Issues)
        {
            TrustIssues.Add(issue);
        }

        IsUntrusted = !report.IsTrusted;
    }

    public override Task<bool> ValidateAsync()
    {
        var errors = ManagedTaskValidator.Validate(Draft.ToTask());
        if (errors.Count > 0)
        {
            return Task.FromResult(Fail(string.Join(Environment.NewLine, errors)));
        }

        var isSafeOrAccepted = !IsUntrusted || Draft.AllowUntrustedLocation;
        return Task.FromResult(isSafeOrAccepted
            || Fail("A standard user could replace this program and gain admin rights. Install it under Program Files, or tick 'Start it anyway'."));
    }

    private void BuildSummary(ManagedTask task)
    {
        SummaryLines.Clear();
        SummaryLines.Add($"Name: {task.Name}");
        SummaryLines.Add($"Command: {task.CommandLine}");
        SummaryLines.Add($"Runs as: {task.AccountDisplay}{(task.RunElevated ? " (elevated, no UAC prompt)" : string.Empty)}");
        SummaryLines.Add($"Started by: {(task.LaunchMode == LaunchMode.Service ? "StartAsAdmin service" : "Task Scheduler")}");
        SummaryLines.Add(task.Delay == TimeSpan.Zero
            ? "Delay after logon: none, starts right away"
            : $"Delay after logon: {DurationFormatter.Format(task.Delay)}");
        SummaryLines.Add(task.IsEnabled ? "Enabled" : "Disabled (saved but not started)");
    }
}
