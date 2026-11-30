using Otools.Net.StartAsAdmin.Core.ManagedTasks;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Validation;

namespace Otools.Net.StartAsAdmin.Core.Tests.ManagedTasks;

public sealed class ManagedTaskFactoryTests
{
    private static readonly StartupEntry _coreTemp = new()
    {
        Id = "reg|x|Core Temp",
        Name = "Core Temp",
        Command = "\"C:\\Program Files\\Core Temp\\Core Temp.exe\" /min",
        Source = StartupSourceKind.Registry,
        Scope = StartupScope.CurrentUser,
        Location = "x",
    };

    [Fact]
    public void FromStartupEntry_CreatesElevatedServiceTaskForAdmin()
    {
        var task = ManagedTaskFactory.FromStartupEntry(_coreTemp, ".\\Admin", TimeSpan.FromSeconds(10));

        Assert.Equal("Core Temp", task.Name);
        Assert.Equal("C:\\Program Files\\Core Temp\\Core Temp.exe", task.ExecutablePath);
        Assert.Equal("/min", task.Arguments);
        Assert.Equal(RunAsAccount.SpecificAccount, task.RunAs);
        Assert.Equal(".\\Admin", task.AccountName);
        Assert.True(task.RunElevated);
        Assert.Equal(LaunchMode.Service, task.LaunchMode);
        Assert.Empty(ManagedTaskValidator.Validate(task));
    }

    [Fact]
    public void FromStartupEntry_RequiresAccount() =>
        Assert.ThrowsAny<ArgumentException>(() => ManagedTaskFactory.FromStartupEntry(_coreTemp, " ", TimeSpan.Zero));

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 15)]
    [InlineData(3, 25)]
    public void StaggeredDelay_SpacesImportedTasks(int index, int expectedSeconds) =>
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), ManagedTaskFactory.StaggeredDelay(index));
}
