using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Security;
using Otools.Net.StartAsAdmin.Core.Validation;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Step 5: summary, safety check and optional test run.</summary>
public sealed partial class ReviewStepViewModel(TaskDraft draft, IStartAsAdminService service) : WizardStepViewModel
{
    [ObservableProperty]
    private bool _isUntrusted;

    [ObservableProperty]
    private bool _testRunAfterSave = true;

    public override string Title => Strings.TaskWizard_ReviewTitle;

    public override string Description => Strings.TaskWizard_ReviewDescription;

    public TaskDraft Draft { get; } = draft;

    public ObservableCollection<string> SummaryLines { get; } = [];

    /// <summary>Why a standard user could change what runs; the service refuses the task unless allowed.</summary>
    public ObservableCollection<string> TrustIssues { get; } = [];

    /// <summary>Non-blocking notes: script hosts, per-user import sources, user-writable data files.</summary>
    public ObservableCollection<string> Warnings { get; } = [];

    public bool HasWarnings => Warnings.Count > 0;

    public override async Task OnEnteredAsync()
    {
        var task = Draft.ToTask();
        BuildSummary(task);
        var report = await service.CheckTaskAsync(task);
        Replace(TrustIssues, report.Issues);
        Replace(Warnings, CollectWarnings(task, report));
        OnPropertyChanged(nameof(HasWarnings));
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
            || Fail(Strings.TaskWizard_UntrustedNotAccepted));
    }

    private static IEnumerable<string> CollectWarnings(ManagedTask task, ExecutableTrustReport report)
    {
        if (task.ImportedFrom is { } entry && StartupEntryRisk.Describe(entry) is { } importWarning)
        {
            yield return importWarning;
        }

        foreach (var warning in report.Warnings ?? [])
        {
            yield return warning;
        }
    }

    private static void Replace(ObservableCollection<string> target, IEnumerable<string> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    private void BuildSummary(ManagedTask task)
    {
        SummaryLines.Clear();
        SummaryLines.Add(UiText.Format(Strings.Review_Name, task.Name));
        SummaryLines.Add(UiText.Format(Strings.Review_Command, task.CommandLine));
        SummaryLines.Add(UiText.Format(task.RunElevated ? Strings.Review_RunsAsElevated : Strings.Review_RunsAs, task.AccountDisplay));
        SummaryLines.Add(task.LaunchMode == LaunchMode.Service ? Strings.Review_StartedByService : Strings.Review_StartedByScheduler);
        SummaryLines.Add(task.Delay == TimeSpan.Zero
            ? Strings.Review_NoDelay
            : UiText.Format(Strings.Review_Delay, DurationFormatter.Format(task.Delay)));
        SummaryLines.Add(task.IsEnabled ? Strings.Common_Enabled : Strings.Review_Disabled);
    }
}
