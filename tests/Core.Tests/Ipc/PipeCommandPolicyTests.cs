using Otools.Net.StartAsAdmin.Core.Ipc;

namespace Otools.Net.StartAsAdmin.Core.Tests.Ipc;

public sealed class PipeCommandPolicyTests
{
    [Theory]
    [InlineData(PipeCommand.SaveTask)]
    [InlineData(PipeCommand.DeleteTask)]
    [InlineData(PipeCommand.SetCredential)]
    [InlineData(PipeCommand.RemoveCredential)]
    [InlineData(PipeCommand.TestRun)]
    [InlineData(PipeCommand.CheckTask)] // reads ACLs as SYSTEM: only the elevated editor needs it
    public void StateChangingCommands_RequireElevatedAdministrator(PipeCommand command) =>
        Assert.True(PipeCommandPolicy.RequiresElevatedAdministrator(command));

    [Theory]
    [InlineData(PipeCommand.GetStatus)]
    [InlineData(PipeCommand.GetTasks)]
    [InlineData(PipeCommand.GetCredentialAccounts)]
    [InlineData(PipeCommand.GetLaunchHistory)]
    [InlineData(PipeCommand.GetBootHistory)]
    public void ReadCommands_AreOpenToLocalUsers(PipeCommand command) =>
        Assert.False(PipeCommandPolicy.RequiresElevatedAdministrator(command));

    [Fact]
    public void EveryCommand_HasAnExplicitDecisionCoveredByTests()
    {
        // Guard: adding a new command must force a conscious decision (and a test above).
        Assert.Equal(11, Enum.GetValues<PipeCommand>().Length);
    }
}
