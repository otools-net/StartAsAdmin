using Otools.Net.StartAsAdmin.App.ViewModels.Wizards;

namespace Otools.Net.StartAsAdmin.App.Tests.Wizards;

public sealed class WizardViewModelTests
{
    [Fact]
    public async Task Start_ActivatesFirstStep()
    {
        var wizard = new TestWizard(new TestStep(), new TestStep());

        await wizard.StartAsync();

        Assert.Equal(0, wizard.CurrentIndex);
        Assert.True(wizard.Steps[0].IsActive);
        Assert.False(wizard.CanGoBack);
        Assert.Equal("Next", wizard.NextText);
        Assert.Equal("Step 1 of 2", wizard.ProgressText);
        Assert.Equal([1, 2], wizard.Steps.Select(s => s.Number));
    }

    [Fact]
    public async Task Next_ValidStep_MovesOnAndMarksCompleted()
    {
        var wizard = new TestWizard(new TestStep(), new TestStep());
        await wizard.StartAsync();

        await wizard.NextCommand.ExecuteAsync(null);

        Assert.Equal(1, wizard.CurrentIndex);
        Assert.True(wizard.Steps[0].IsCompleted);
        Assert.True(wizard.IsLastStep);
        Assert.Equal("Finish", wizard.NextText);
        Assert.Equal(1, ((TestStep)wizard.Steps[1]).EnteredCount);
    }

    [Fact]
    public async Task Next_InvalidStep_StaysWithError()
    {
        var wizard = new TestWizard(new TestStep { IsValid = false }, new TestStep());
        await wizard.StartAsync();

        await wizard.NextCommand.ExecuteAsync(null);

        Assert.Equal(0, wizard.CurrentIndex);
        Assert.Equal("invalid", wizard.CurrentStep.ErrorMessage);
    }

    [Fact]
    public async Task Next_OnLastStep_FinishesAndRequestsClose()
    {
        var wizard = new TestWizard(new TestStep());
        bool? closed = null;
        wizard.CloseRequested += (_, completed) => closed = completed;
        await wizard.StartAsync();

        await wizard.NextCommand.ExecuteAsync(null);

        Assert.True(wizard.Finished);
        Assert.True(closed);
    }

    [Fact]
    public async Task Finish_ThrowingExpectedError_ShowsItOnStep()
    {
        var wizard = new TestWizard(new TestStep()) { FinishError = new InvalidOperationException("save failed") };
        await wizard.StartAsync();

        await wizard.NextCommand.ExecuteAsync(null);

        Assert.Equal("save failed", wizard.CurrentStep.ErrorMessage);
        Assert.False(wizard.IsBusy);
    }

    [Fact]
    public async Task Back_ReturnsWithoutValidation()
    {
        var wizard = new TestWizard(new TestStep(), new TestStep { IsValid = false });
        await wizard.StartAsync();
        await wizard.NextCommand.ExecuteAsync(null);

        await wizard.BackCommand.ExecuteAsync(null);

        Assert.Equal(0, wizard.CurrentIndex);
        Assert.False(wizard.Steps[0].IsCompleted);
    }

    [Fact]
    public void Cancel_RequestsCloseWithoutCompletion()
    {
        var wizard = new TestWizard(new TestStep());
        bool? closed = null;
        wizard.CloseRequested += (_, completed) => closed = completed;

        wizard.CancelCommand.Execute(null);

        Assert.False(closed);
    }

    private sealed class TestStep : WizardStepViewModel
    {
        public bool IsValid { get; init; } = true;

        public int EnteredCount { get; private set; }

        public override string Title => "Test";

        public override string Description => "Test step";

        public override Task OnEnteredAsync()
        {
            EnteredCount++;
            return Task.CompletedTask;
        }

        public override Task<bool> ValidateAsync() => Task.FromResult(IsValid || Fail("invalid"));
    }

    private sealed class TestWizard(params WizardStepViewModel[] steps) : WizardViewModel(steps)
    {
        public bool Finished { get; private set; }

        public Exception? FinishError { get; init; }

        public override string Title => "Test wizard";

        protected override Task<bool> FinishAsync()
        {
            if (FinishError is not null)
            {
                throw FinishError;
            }

            Finished = true;
            return Task.FromResult(true);
        }
    }
}
