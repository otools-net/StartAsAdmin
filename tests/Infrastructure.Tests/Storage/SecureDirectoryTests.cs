using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Storage;

public sealed class SecureDirectoryTests
{
    private static readonly SecurityIdentifier _system = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier _administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);

    [Fact]
    public void BuildSecurity_SystemOnly_HasNoInheritanceAndOneRule()
    {
        var security = SecureDirectory.BuildSecurity(allowAdministrators: false);

        Assert.True(security.AreAccessRulesProtected);
        var rule = Assert.Single(Rules(security));
        Assert.Equal(_system, rule.IdentityReference);
        Assert.Equal(FileSystemRights.FullControl, rule.FileSystemRights);
    }

    [Fact]
    public void BuildSecurity_WithAdministrators_AddsAdministratorsRule()
    {
        var identities = Rules(SecureDirectory.BuildSecurity(allowAdministrators: true)).Select(r => r.IdentityReference).ToList();

        Assert.Equal(2, identities.Count);
        Assert.Contains(_system, identities);
        Assert.Contains(_administrators, identities);
    }

    [Fact]
    public void BuildSecurity_NeverGrantsUsers()
    {
        var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);

        Assert.DoesNotContain(Rules(SecureDirectory.BuildSecurity(true)), r => r.IdentityReference == users);
    }

    private static IEnumerable<FileSystemAccessRule> Rules(DirectorySecurity security) =>
        security.GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>();
}
