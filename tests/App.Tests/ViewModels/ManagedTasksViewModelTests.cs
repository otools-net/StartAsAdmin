using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Tests.TestSupport;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.Tests.ViewModels;

public sealed class ManagedTasksViewModelTests
{
    private readonly IStartAsAdminService _service = Substitute.For<IStartAsAdminService>();
    private readonly IWizardService _wizards = Substitute.For<IWizardService>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();
    private readonly INotificationService _notifications = Substitute.For<INotificationService>();

    private ManagedTasksViewModel Create(AppSession? session = null) =>
        new(_service, _wizards, _dialogs, _notifications, session ?? AppTestData.ElevatedSession);

    [Fact]
    public async Task Load_ShowsTasks()
    {
        _service.GetTasksAsync().Returns([AppTestData.Task("A"), AppTestData.Task("B")]);
        var vm = Create();

        await vm.LoadAsync();

        Assert.Equal(["A", "B"], vm.Tasks.Select(t => t.Name));
        Assert.False(vm.IsEmpty);
        Assert.True(vm.CanEdit);
    }

    [Fact]
    public async Task Load_ServiceDown_ShowsMessageAndDisablesEditing()
    {
        _service.GetTasksAsync().ThrowsAsync(new ServiceUnavailableException("The StartAsAdmin service is not running."));
        var vm = Create();

        await vm.LoadAsync();

        Assert.False(vm.IsServiceAvailable);
        Assert.False(vm.CanEdit);
        Assert.Contains("not running", vm.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadOnlySession_CannotEdit()
    {
        _service.GetTasksAsync().Returns([]);
        var vm = Create(AppTestData.ReadOnlySession);

        await vm.LoadAsync();

        Assert.False(vm.CanEdit);
        Assert.True(vm.IsEmpty);
    }

    [Fact]
    public async Task ToggleEnabled_SavesInvertedFlag()
    {
        var task = AppTestData.Task(enabled: true);
        _service.GetTasksAsync().Returns([task]);
        var vm = Create();
        await vm.LoadAsync();

        await vm.ToggleEnabledCommand.ExecuteAsync(vm.Tasks[0]);

        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Id == task.Id && !t.IsEnabled));
    }

    [Fact]
    public async Task Delete_Confirmed_DeletesTask()
    {
        var task = AppTestData.Task();
        _service.GetTasksAsync().Returns([task]);
        _dialogs.ConfirmAsync(default!, default!, default!).ReturnsForAnyArgs(true);
        var vm = Create();
        await vm.LoadAsync();

        await vm.DeleteCommand.ExecuteAsync(vm.Tasks[0]);

        await _service.Received(1).DeleteTaskAsync(task.Id);
    }

    [Fact]
    public async Task TestRun_Success_ShowsSuccess()
    {
        var task = AppTestData.Task();
        _service.GetTasksAsync().Returns([task]);
        _service.TestRunAsync(task.Id).Returns(new LaunchRecord { TaskId = task.Id, TaskName = task.Name, Succeeded = true });
        var vm = Create();
        await vm.LoadAsync();

        await vm.TestRunCommand.ExecuteAsync(vm.Tasks[0]);

        _notifications.Received(1).ShowSuccess("Started", Arg.Any<string>());
    }

    [Fact]
    public async Task TestRun_FailedLaunch_ShowsReason()
    {
        var task = AppTestData.Task();
        _service.GetTasksAsync().Returns([task]);
        _service.TestRunAsync(task.Id).Returns(LaunchRecord.Failed(task, new LaunchContext(1, DateTimeOffset.Now, LaunchTrigger.TestRun), "Blocked for safety"));
        var vm = Create();
        await vm.LoadAsync();

        await vm.TestRunCommand.ExecuteAsync(vm.Tasks[0]);

        _notifications.Received(1).ShowError("Did not start", "Blocked for safety");
    }

    [Fact]
    public async Task MoveDown_RewritesOrderOfAllTasks()
    {
        var first = AppTestData.Task("First");
        var second = AppTestData.Task("Second");
        _service.GetTasksAsync().Returns([first, second]);
        var vm = Create();
        await vm.LoadAsync();

        await vm.MoveDownCommand.ExecuteAsync(vm.Tasks[0]);

        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Id == second.Id && t.Order == 0));
        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Id == first.Id && t.Order == 1));
    }

    [Fact]
    public async Task MoveUp_OnFirstTask_DoesNothing()
    {
        _service.GetTasksAsync().Returns([AppTestData.Task("Only")]);
        var vm = Create();
        await vm.LoadAsync();

        await vm.MoveUpCommand.ExecuteAsync(vm.Tasks[0]);

        await _service.DidNotReceiveWithAnyArgs().SaveTaskAsync(default!);
    }

    [Fact]
    public async Task MoveTo_DraggedToTheEnd_RewritesOrderOfAllTasks()
    {
        var a = AppTestData.Task("A");
        var b = AppTestData.Task("B");
        var c = AppTestData.Task("C");
        _service.GetTasksAsync().Returns([a, b, c]);
        var vm = Create();
        await vm.LoadAsync();

        await vm.MoveToCommand.ExecuteAsync(new ItemMove(vm.Tasks[0], 2));

        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Id == b.Id && t.Order == 0));
        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Id == c.Id && t.Order == 1));
        await _service.Received(1).SaveTaskAsync(Arg.Is<ManagedTask>(t => t.Id == a.Id && t.Order == 2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2)]
    public async Task MoveTo_SamePositionOrOutOfRange_DoesNothing(int newIndex)
    {
        _service.GetTasksAsync().Returns([AppTestData.Task("A"), AppTestData.Task("B")]);
        var vm = Create();
        await vm.LoadAsync();

        await vm.MoveToCommand.ExecuteAsync(new ItemMove(vm.Tasks[0], newIndex));

        await _service.DidNotReceiveWithAnyArgs().SaveTaskAsync(default!);
    }

    [Fact]
    public async Task MoveTo_NotElevated_CannotExecute()
    {
        _service.GetTasksAsync().Returns([AppTestData.Task("A"), AppTestData.Task("B")]);
        var vm = Create(AppTestData.ReadOnlySession);
        await vm.LoadAsync();

        Assert.False(vm.MoveToCommand.CanExecute(new ItemMove(vm.Tasks[0], 1)));
    }

    [Fact]
    public async Task MoveTo_ServiceGoesDown_CannotExecute()
    {
        _service.GetTasksAsync().Returns([AppTestData.Task("A")]);
        var vm = Create();
        await vm.LoadAsync();
        Assert.True(vm.MoveToCommand.CanExecute(null));

        _service.GetTasksAsync().ThrowsAsync(new ServiceUnavailableException("down"));
        await vm.LoadAsync();

        Assert.False(vm.MoveToCommand.CanExecute(null));
    }

    [Fact]
    public async Task Add_WhenWizardSaves_ReloadsAndNotifies()
    {
        _service.GetTasksAsync().Returns([]);
        _wizards.ShowTaskEditor(null, null).Returns(AppTestData.Task());
        var vm = Create();

        await vm.AddCommand.ExecuteAsync(null);

        await _service.Received(1).GetTasksAsync();
        _notifications.Received(1).ShowSuccess("Task added", Arg.Any<string>());
    }

    [Fact]
    public void ItemViewModel_DescribesTaskForPeople()
    {
        var item = new ManagedTaskItemViewModel(AppTestData.Task() with { LaunchMode = LaunchMode.TaskScheduler, Delay = TimeSpan.Zero });

        Assert.Equal("Admin · elevated", item.AccountText);
        Assert.Equal("Task Scheduler (no UI)", item.ModeText);
        Assert.Equal("At logon", item.DelayText);
        Assert.Null(item.ChangedText);
    }

    [Fact]
    public void ItemViewModel_ShowsWhoChangedTheTask()
    {
        var item = new ManagedTaskItemViewModel(AppTestData.Task() with { LastChangedBy = @"PC\Admin", LastChangedAt = DateTimeOffset.UnixEpoch });

        Assert.StartsWith(@"Changed by PC\Admin · ", item.ChangedText, StringComparison.Ordinal);
    }
}
