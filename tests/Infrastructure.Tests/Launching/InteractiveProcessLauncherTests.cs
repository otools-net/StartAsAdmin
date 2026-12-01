using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Launching;

public sealed class InteractiveProcessLauncherTests
{
    private static readonly ManagedTask Task = new()
    {
        Name = "Core Temp",
        ExecutablePath = @"C:\Program Files\Core Temp\Core Temp.exe",
        RunAs = RunAsAccount.SpecificAccount,
        AccountName = @"PC\Master",
        RunElevated = true,
    };

    private static readonly LaunchContext Context = new(1, DateTimeOffset.UnixEpoch, LaunchTrigger.TestRun);

    [Fact]
    public async Task MissingPassword_FailsAndNamesTheStoredAccounts()
    {
        var vault = Substitute.For<ICredentialVault>();
        vault.TryGetPassword(Arg.Any<string>()).Returns((string?)null);
        vault.GetAccountNames().Returns([@".\Admin"]);

        var record = await CreateLauncher(vault).LaunchAsync(Task, Context, CancellationToken.None);

        Assert.False(record.Succeeded);
        Assert.Contains(@"'PC\Master', which StartAsAdmin looked up as PC\MASTER.", record.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains(@"Stored accounts: '.\Admin' (.\ADMIN)", record.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingPassword_EmptyVault_SaysNothingIsStored()
    {
        var vault = Substitute.For<ICredentialVault>();
        vault.TryGetPassword(Arg.Any<string>()).Returns((string?)null);
        vault.GetAccountNames().Returns([]);
        vault.DescribeStorage().Returns("Vault 'x' (file exists: False).");

        var record = await CreateLauncher(vault).LaunchAsync(Task, Context, CancellationToken.None);

        Assert.Contains("No accounts are stored. Vault 'x' (file exists: False).", record.ErrorMessage, StringComparison.Ordinal);
    }

    private static InteractiveProcessLauncher CreateLauncher(ICredentialVault vault) =>
        new(vault, Substitute.For<IDesktopAccessProvider>(), TimeProvider.System, NullLogger<InteractiveProcessLauncher>.Instance);
}
