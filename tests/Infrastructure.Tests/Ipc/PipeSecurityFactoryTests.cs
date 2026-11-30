using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Ipc;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Ipc;

public sealed class PipeSecurityFactoryTests
{
    private static readonly SecurityIdentifier _authenticatedUsers = new(WellKnownSidType.AuthenticatedUserSid, null);
    private static readonly SecurityIdentifier _network = new(WellKnownSidType.NetworkSid, null);

    private static List<PipeAccessRule> Rules() =>
        PipeSecurityFactory.Create().GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<PipeAccessRule>().ToList();

    [Fact]
    public void Create_DeniesNetworkClients() =>
        Assert.Contains(Rules(), r => r.IdentityReference == _network && r.AccessControlType == AccessControlType.Deny);

    [Fact]
    public void Create_LocalUsersCanTalkButNotCreateServerInstances()
    {
        var rule = Assert.Single(Rules(), r => r.IdentityReference == _authenticatedUsers);

        Assert.Equal(AccessControlType.Allow, rule.AccessControlType);
        Assert.True(rule.PipeAccessRights.HasFlag(PipeAccessRights.ReadWrite));
        Assert.False(rule.PipeAccessRights.HasFlag(PipeAccessRights.CreateNewInstance));
        Assert.False(rule.PipeAccessRights.HasFlag(PipeAccessRights.ChangePermissions));
    }

    [Theory]
    [InlineData(WellKnownSidType.LocalSystemSid, true)]
    [InlineData(WellKnownSidType.BuiltinAdministratorsSid, true)]
    [InlineData(WellKnownSidType.BuiltinUsersSid, false)]
    [InlineData(WellKnownSidType.AuthenticatedUserSid, false)]
    public void IsTrustedServerOwner_OnlySystemOrAdministrators(WellKnownSidType owner, bool expected) =>
        Assert.Equal(expected, PipeSecurityFactory.IsTrustedServerOwner(new SecurityIdentifier(owner, null)));

    [Fact]
    public void IsTrustedServerOwner_Null_IsFalse() => Assert.False(PipeSecurityFactory.IsTrustedServerOwner(null));
}
