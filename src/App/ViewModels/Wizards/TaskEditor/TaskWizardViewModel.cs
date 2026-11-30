using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.ManagedTasks;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;

/// <summary>Creates or edits a managed task in five guided steps.</summary>
public sealed class TaskWizardViewModel : WizardViewModel
{
    /// <summary>Suggested when no admin account is known yet.</summary>
    public const string DefaultAdminAccount = @".\Admin";

    private readonly IStartAsAdminService _service;
    private readonly IStartupCatalog _catalog;
    private readonly StartupEntry? _sourceEntry;
    private readonly bool _isNew;

    private TaskWizardViewModel(TaskDraft draft, IStartAsAdminService service, IStartupCatalog catalog, IShellService shell, StartupEntry? sourceEntry, bool isNew)
        : base(CreateSteps(draft, service, shell))
    {
        Draft = draft;
        _service = service;
        _catalog = catalog;
        _sourceEntry = sourceEntry;
        _isNew = isNew;
    }

    public override string Title => _isNew ? Strings.TaskWizard_NewTitle : UiText.Format(Strings.TaskWizard_EditTitle, Draft.Name);

    public TaskDraft Draft { get; }

    /// <summary>The saved task once the wizard finished.</summary>
    public ManagedTask? Result { get; private set; }

    /// <summary>Outcome of the optional test run after saving.</summary>
    public LaunchRecord? TestRunResult { get; private set; }

    public ReviewStepViewModel Review => (ReviewStepViewModel)Steps[^1];

    protected override string FinishText => Strings.TaskWizard_Save;

    /// <summary>Builds the wizard for a new task, an existing task, or a startup entry to convert.</summary>
    /// <param name="service">Service client used to save and test the task.</param>
    /// <param name="catalog">Startup entries (the converted entry is disabled after saving).</param>
    /// <param name="shell">File picker.</param>
    /// <param name="existing">Task to edit, or null for a new one.</param>
    /// <param name="sourceEntry">Startup entry to convert (disabled after saving), or null.</param>
    /// <param name="defaultAccount">Account suggested for new tasks (usually the Admin account).</param>
    public static TaskWizardViewModel Create(
        IStartAsAdminService service,
        IStartupCatalog catalog,
        IShellService shell,
        ManagedTask? existing,
        StartupEntry? sourceEntry,
        string? defaultAccount)
    {
        var draft = TaskDraft.FromTask(existing ?? CreateStartingPoint(sourceEntry, defaultAccount));
        return new TaskWizardViewModel(draft, service, catalog, shell, sourceEntry, existing is null);
    }

    private static ManagedTask CreateStartingPoint(StartupEntry? sourceEntry, string? defaultAccount)
    {
        if (sourceEntry is not null)
        {
            return ManagedTaskFactory.FromStartupEntry(sourceEntry, defaultAccount ?? DefaultAdminAccount, ManagedTaskFactory.DefaultDelay);
        }

        return new ManagedTask
        {
            Name = string.Empty,
            ExecutablePath = string.Empty,
            AccountName = defaultAccount,
            Delay = ManagedTaskFactory.DefaultDelay,
        };
    }

    protected override async Task<bool> FinishAsync()
    {
        Result = await _service.SaveTaskAsync(Draft.ToTask());
        if (_sourceEntry is not null && ManagedTaskFactory.WillBeTurnedOff(_sourceEntry))
        {
            // The original entry would still trigger the UAC prompt at logon: turn it off.
            await _catalog.SetEnabledAsync(_sourceEntry, false);
        }

        if (Review.TestRunAfterSave && Result.IsEnabled)
        {
            TestRunResult = await _service.TestRunAsync(Result.Id);
        }

        return true;
    }

    private static List<WizardStepViewModel> CreateSteps(TaskDraft draft, IStartAsAdminService service, IShellService shell) =>
    [
        new ProgramStepViewModel(draft, shell),
        new AccountStepViewModel(draft, service),
        new LaunchModeStepViewModel(draft),
        new TimingStepViewModel(draft),
        new ReviewStepViewModel(draft, service),
    ];
}
