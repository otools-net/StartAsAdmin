using System.Security.AccessControl;
using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>Creates folders whose ACL only allows SYSTEM (and optionally Administrators).</summary>
public static class SecureDirectory
{
    /// <summary>Creates <paramref name="path"/> if needed and replaces its ACL (inheritance disabled).</summary>
    public static void EnsureRestricted(string path, bool allowAdministrators)
    {
        var directory = Directory.CreateDirectory(path);
        directory.SetAccessControl(BuildSecurity(allowAdministrators));
    }

    /// <summary>The ACL applied by <see cref="EnsureRestricted"/>. Public for tests.</summary>
    public static DirectorySecurity BuildSecurity(bool allowAdministrators)
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(FullControl(WellKnownSidType.LocalSystemSid));
        if (allowAdministrators)
        {
            security.AddAccessRule(FullControl(WellKnownSidType.BuiltinAdministratorsSid));
        }

        return security;
    }

    private static FileSystemAccessRule FullControl(WellKnownSidType sidType) => new(
        new SecurityIdentifier(sidType, null),
        FileSystemRights.FullControl,
        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
        PropagationFlags.None,
        AccessControlType.Allow);
}
