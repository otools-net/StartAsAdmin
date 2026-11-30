using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Storage;

public sealed class DataFolderTrustTests
{
    private static readonly SecurityIdentifier _system = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier _administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier _users = new(WellKnownSidType.BuiltinUsersSid, null);

    /// <summary>Some standard user (a made-up domain SID; it does not have to resolve).</summary>
    private static readonly SecurityIdentifier _attacker = new("S-1-5-21-1111111111-2222222222-3333333333-1001");

    [Fact]
    public void Inspect_SystemOwnedWithTrustedRules_HasNoIssues()
    {
        var security = Security(_system, (_system, FileSystemRights.FullControl), (_administrators, FileSystemRights.FullControl));

        Assert.Empty(DataFolderTrust.Default.Inspect(security, DataFolderTrust.TamperRights));
    }

    [Fact]
    public void Inspect_UserOwnsTheObject_IsAnIssueEvenWithAClean()
    {
        // The owner can rewrite the ACL at any time, so a clean ACL does not help.
        var security = Security(_attacker, (_system, FileSystemRights.FullControl));

        var issue = Assert.Single(DataFolderTrust.Default.Inspect(security, DataFolderTrust.TamperRights));
        Assert.Contains("owned by", issue, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(FileSystemRights.WriteData)]
    [InlineData(FileSystemRights.Delete)]
    [InlineData(FileSystemRights.ChangePermissions)]
    [InlineData(FileSystemRights.TakeOwnership)]
    public void Inspect_UserCanTamper_IsAnIssue(FileSystemRights rights)
    {
        var security = Security(_system, (_attacker, rights));

        Assert.Single(DataFolderTrust.Default.Inspect(security, DataFolderTrust.TamperRights));
    }

    [Fact]
    public void Inspect_UsersMayOnlyRead_HasNoIssues()
    {
        var security = Security(_system, (_users, FileSystemRights.ReadAndExecute));

        Assert.Empty(DataFolderTrust.Default.Inspect(security, DataFolderTrust.TamperRights));
    }

    [Fact]
    public void Inspect_VendorRights_AllowCreatingFoldersButNotDeleting()
    {
        var createOnly = Security(_system, (_users, FileSystemRights.CreateDirectories | FileSystemRights.CreateFiles));
        var deleteChild = Security(_system, (_users, FileSystemRights.DeleteSubdirectoriesAndFiles));

        Assert.Empty(DataFolderTrust.Default.Inspect(createOnly, DataFolderTrust.VendorTamperRights));
        Assert.Single(DataFolderTrust.Default.Inspect(deleteChild, DataFolderTrust.VendorTamperRights));
    }

    [Fact]
    public void RepairOwner_IsAlwaysTrusted()
    {
        var trust = new DataFolderTrust(_attacker);

        Assert.True(trust.IsTrusted(_attacker));
        Assert.False(DataFolderTrust.Default.IsTrusted(_attacker));
    }

    private static DirectorySecurity Security(SecurityIdentifier owner, params (SecurityIdentifier Identity, FileSystemRights Rights)[] rules)
    {
        var security = new DirectorySecurity();
        security.SetOwner(owner);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var (identity, rights) in rules)
        {
            security.AddAccessRule(new FileSystemAccessRule(identity, rights, AccessControlType.Allow));
        }

        return security;
    }
}
