using NSubstitute;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.Tests.Wizards;

public sealed class TaskWizardTests
{
    private static readonly string _realExe = Path.Combine(Environment.SystemDirectory, "notepad.exe");

    private readonly IStartAsAdminService _service = Substitute.For<IStartAsAdminService>();
    private readonly IStartupCatalog _catalog = Substitute.For<IStartupCatalog>();
    private readonly IShellService _shell = Substitute.For<IShellService>();

    public TaskWizardTests()
    {
        _service.GetCredentialAccountsAsync().Returns([@".\Admin"]);
        _service.CheckTaskAsync(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(true, []));
        _service.SaveTaskAsync(Arg.Any<ManagedTask>()).Returns(call => call.Arg<ManagedTask>());
    }

    [Fact]
    public void TaskDraft_RoundTripsTask()
    {
        var task = AppTestData.Task() with { Arguments = "/min", WorkingDirectory = @"D:\w", Order = 4, AllowUntrustedLocation = true };

        Assert.Equal(task, TaskDraft.FromTask(task).ToTask());
    }

    [Fact]
    public void TaskDraft_NewTask_OffersNoDelay() =>
        Assert.Equal(0, new TaskDraft().DelaySeconds);

    [Fact]
    public void TaskDraft_KeepsImportedFromWhenEdited()
    {
        var task = AppTestData.Task() with { ImportedFrom = AppTestData.Entry() };
        var draft = TaskDraft.FromTask(task);

        draft.Name = "Renamed";

        Assert.Equal(task.ImportedFrom, draft.ToTask().ImportedFrom);
    }

    [Fact]
    public void TaskDraft_TrimsInputAndDropsAccountForOtherRunAs()
    {
        var draft = TaskDraft.FromTask(AppTestData.Task());
        draft.ExecutablePath = "  \"C:\\x.exe\"  ";
        draft.RunAs = RunAsAccount.LocalSystem;
        draft.DelaySeconds = 9.6;

        var task = draft.ToTask();

        Assert.Equal(@"C:\x.exe", task.ExecutablePath);
        Assert.Null(task.AccountName);
        Assert.Equal(TimeSpan.FromSeconds(10), task.Delay);
    }

    [Fact]
    public void Create_FromStartupEntry_PrefillsElevatedAdminTask()
    {
        var wizard = TaskWizardViewModel.Create(_service, _catalog, _shell, null, AppTestData.Entry(), @".\Admin");

        Assert.Equal("Core Temp", wizard.Draft.Name);
        Assert.Equal(@"C:\Program Files\Core Temp\Core Temp.exe", wizard.Draft.ExecutablePath);
        Assert.Equal("/min", wizard.Draft.Arguments);
        Assert.True(wizard.Draft.RunElevated);
        Assert.Equal("New startup task", wizard.Title);
    }

    [Fact]
    public async Task ProgramStep_MissingFile_Fails()
    {
        var draft = new TaskDraft { ExecutablePath = @"C:\does-not-exist\x.exe" };

        Assert.False(await new ProgramStepViewModel(draft, _shell).ValidateAsync());
    }

    [Fact]
    public async Task ProgramStep_ExistingFile_SuggestsName()
    {
        var draft = new TaskDraft { ExecutablePath = _realExe };

        Assert.True(await new ProgramStepViewModel(draft, _shell).ValidateAsync());
        Assert.Equal("notepad", draft.Name);
    }

    [Fact]
    public void ProgramStep_Browse_UsesPickedFile()
    {
        var draft = new TaskDraft();
        _shell.PickExecutable(Arg.Any<string?>()).Returns(@"C:\Tools\tool.exe");

        new ProgramStepViewModel(draft, _shell).BrowseCommand.Execute(null);

        Assert.Equal(@"C:\Tools\tool.exe", draft.ExecutablePath);
        Assert.Equal("tool", draft.Name);
    }

    [Fact]
    public async Task AccountStep_KnownAccount_NeedsNoPassword()
    {
        var draft = new TaskDraft { AccountName = "admin" };
        var step = new AccountStepViewModel(draft, _service);
        await step.OnEnteredAsync();

        Assert.False(step.NeedsPassword);
        Assert.True(await step.ValidateAsync());
        await _service.DidNotReceiveWithAnyArgs().SetCredentialAsync(default!, default!);
    }

    [Fact]
    public async Task AccountStep_NewAccount_StoresPasswordThroughService()
    {
        var draft = new TaskDraft { AccountName = @"CONTOSO\ops" };
        var step = new AccountStepViewModel(draft, _service);
        await step.OnEnteredAsync();
        Assert.True(step.NeedsPassword);

        Assert.False(await step.ValidateAsync());
        step.Password = "pw";
        Assert.True(await step.ValidateAsync());

        await _service.Received(1).SetCredentialAsync(@"CONTOSO\ops", "pw");
        Assert.Equal(string.Empty, step.Password);
    }

    [Fact]
    public void AccountStep_RadioButtonsMapToRunAs()
    {
        var draft = new TaskDraft();
        var step = new AccountStepViewModel(draft, _service) { IsCurrentUser = true };

        Assert.Equal(RunAsAccount.CurrentUser, draft.RunAs);
        Assert.True(step.ShowCurrentUserElevationHint);
    }

    [Fact]
    public async Task LaunchModeStep_CurrentUser_ForcesServiceMode()
    {
        var draft = new TaskDraft { RunAs = RunAsAccount.CurrentUser, LaunchMode = LaunchMode.TaskScheduler };
        var step = new LaunchModeStepViewModel(draft);

        await step.OnEnteredAsync();

        Assert.False(step.IsTaskSchedulerAvailable);
        Assert.Equal(LaunchMode.Service, draft.LaunchMode);
        Assert.True(await step.ValidateAsync());
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(3600, true)]
    [InlineData(3601, false)]
    public async Task TimingStep_ValidatesRange(double seconds, bool expected) =>
        Assert.Equal(expected, await new TimingStepViewModel(new TaskDraft { DelaySeconds = seconds }).ValidateAsync());

    [Fact]
    public async Task ReviewStep_UntrustedProgram_RequiresExplicitConsent()
    {
        _service.CheckTaskAsync(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(false, ["Users can modify it."]));
        var draft = TaskDraft.FromTask(AppTestData.Task());
        var step = new ReviewStepViewModel(draft, _service);
        await step.OnEnteredAsync();

        Assert.True(step.IsUntrusted);
        Assert.False(await step.ValidateAsync());

        draft.AllowUntrustedLocation = true;
        Assert.True(await step.ValidateAsync());
        Assert.Contains(step.SummaryLines, l => l.Contains("no UAC prompt", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReviewStep_SendsTheWholeTaskForChecking()
    {
        var task = AppTestData.Task() with { Arguments = @"/c C:\Users\x\run.bat", WorkingDirectory = @"C:\Users\x" };
        var step = new ReviewStepViewModel(TaskDraft.FromTask(task), _service);

        await step.OnEnteredAsync();

        await _service.Received().CheckTaskAsync(Arg.Is<ManagedTask>(t => t.Arguments == task.Arguments && t.WorkingDirectory == task.WorkingDirectory));
    }

    [Fact]
    public async Task ReviewStep_ShowsServiceWarningsAndPerUserImportSource_WithoutBlocking()
    {
        _service.CheckTaskAsync(Arg.Any<ManagedTask>()).Returns(new ExecutableTrustReport(true, [], ["cmd.exe runs whatever its arguments tell it to."]));
        var task = AppTestData.Task() with { ImportedFrom = AppTestData.Entry(scope: StartupScope.CurrentUser) };
        var step = new ReviewStepViewModel(TaskDraft.FromTask(task), _service);

        await step.OnEnteredAsync();

        Assert.True(step.HasWarnings);
        Assert.Equal(2, step.Warnings.Count);
        Assert.Contains(step.Warnings, w => w.Contains("Any program that you run", StringComparison.Ordinal));
        Assert.True(await step.ValidateAsync());
    }

    [Fact]
    public async Task ReviewStep_AllUsersImportAndCleanReport_HasNoWarnings()
    {
        var task = AppTestData.Task() with { ImportedFrom = AppTestData.Entry(scope: StartupScope.AllUsers) };
        var step = new ReviewStepViewModel(TaskDraft.FromTask(task), _service);

        await step.OnEnteredAsync();

        Assert.False(step.HasWarnings);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    public async Task ReviewStep_DescribesDelay(int seconds)
    {
        var delay = TimeSpan.FromSeconds(seconds);
        var draft = TaskDraft.FromTask(AppTestData.Task() with { Delay = delay });
        var step = new ReviewStepViewModel(draft, _service);

        await step.OnEnteredAsync();

        var expected = seconds == 0
            ? "Delay after logon: none, starts right away"
            : $"Delay after logon: {Otools.Net.StartAsAdmin.Core.Dashboard.DurationFormatter.Format(delay)}";
        Assert.Contains(expected, step.SummaryLines);
    }

    [Fact]
    public async Task Finish_SavesDisablesSourceEntryAndTestRuns()
    {
        var entry = AppTestData.Entry();
        var wizard = TaskWizardViewModel.Create(_service, _catalog, _shell, null, entry, @".\Admin");
        wizard.Draft.ExecutablePath = _realExe;
        _service.TestRunAsync(Arg.Any<Guid>()).Returns(call => new LaunchRecord { TaskId = call.Arg<Guid>(), TaskName = "x", Succeeded = true });
        await wizard.StartAsync();

        while (!wizard.IsLastStep)
        {
            await wizard.NextCommand.ExecuteAsync(null);
            Assert.Null(wizard.CurrentStep.ErrorMessage);
        }

        await wizard.NextCommand.ExecuteAsync(null);

        Assert.NotNull(wizard.Result);
        Assert.Equal(entry, wizard.Result.ImportedFrom);
        await _catalog.Received(1).SetEnabledAsync(entry, false);
        Assert.True(wizard.TestRunResult?.Succeeded);
    }

    [Fact]
    public async Task Finish_EditingExisting_DoesNotTouchStartupEntries()
    {
        var existing = AppTestData.Task() with { ExecutablePath = _realExe };
        var wizard = TaskWizardViewModel.Create(_service, _catalog, _shell, existing, null, null);
        wizard.Review.TestRunAfterSave = false;
        await wizard.StartAsync();

        while (!wizard.IsLastStep)
        {
            await wizard.NextCommand.ExecuteAsync(null);
        }

        await wizard.NextCommand.ExecuteAsync(null);

        Assert.Equal(existing.Id, wizard.Result?.Id);
        await _catalog.DidNotReceiveWithAnyArgs().SetEnabledAsync(default!, default);
        await _service.DidNotReceive().TestRunAsync(Arg.Any<Guid>());
        Assert.StartsWith("Edit", wizard.Title, StringComparison.Ordinal);
    }
}
