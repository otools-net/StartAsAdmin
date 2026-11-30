using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Validation;

namespace Otools.Net.StartAsAdmin.Core.Tests.Validation;

public sealed class ManagedTaskValidatorTests
{
    private static readonly ManagedTask _validTask = new()
    {
        Name = "Core Temp",
        ExecutablePath = "C:\\Program Files\\Core Temp\\Core Temp.exe",
        RunAs = RunAsAccount.SpecificAccount,
        AccountName = ".\\Admin",
        Delay = TimeSpan.FromSeconds(10),
    };

    [Fact]
    public void Validate_ValidTask_HasNoErrors() =>
        Assert.Empty(ManagedTaskValidator.Validate(_validTask));

    [Fact]
    public void Validate_MissingName_ReportsError() =>
        AssertSingleError(_validTask with { Name = " " }, "name");

    [Fact]
    public void Validate_TooLongName_ReportsError() =>
        AssertSingleError(_validTask with { Name = new string('a', ManagedTaskValidator.MaxNameLength + 1) }, "at most");

    [Fact]
    public void Validate_MissingExecutable_ReportsError() =>
        AssertSingleError(_validTask with { ExecutablePath = "" }, "program");

    [Fact]
    public void Validate_RelativeExecutable_ReportsError() =>
        AssertSingleError(_validTask with { ExecutablePath = "app.exe" }, "full path");

    [Theory]
    [InlineData(-1)]
    [InlineData(3601)]
    public void Validate_DelayOutOfRange_ReportsError(int seconds) =>
        AssertSingleError(_validTask with { Delay = TimeSpan.FromSeconds(seconds) }, "delay");

    [Fact]
    public void Validate_SpecificAccountWithoutName_ReportsError() =>
        AssertSingleError(_validTask with { AccountName = null }, "account");

    [Fact]
    public void Validate_TaskSchedulerWithCurrentUser_ReportsError() =>
        AssertSingleError(
            _validTask with { LaunchMode = LaunchMode.TaskScheduler, RunAs = RunAsAccount.CurrentUser },
            "Task Scheduler");

    [Fact]
    public void Validate_TaskSchedulerWithSystem_IsValid() =>
        Assert.Empty(ManagedTaskValidator.Validate(
            _validTask with { LaunchMode = LaunchMode.TaskScheduler, RunAs = RunAsAccount.LocalSystem }));

    private static void AssertSingleError(ManagedTask task, string expectedFragment)
    {
        var error = Assert.Single(ManagedTaskValidator.Validate(task));
        Assert.Contains(expectedFragment, error, StringComparison.OrdinalIgnoreCase);
    }
}
