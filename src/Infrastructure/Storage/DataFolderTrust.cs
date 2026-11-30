using System.Security.AccessControl;
using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>
/// Who may own or change the service's data folder, and which identity the guard makes the owner when
/// it repairs something. Production uses <see cref="Default"/>; tests pass their own account as the
/// repair owner because a standard user cannot give files to SYSTEM.
/// </summary>
public sealed class DataFolderTrust
{
    /// <summary>Rights that let an identity replace, re-permission or take over an object.</summary>
    public const FileSystemRights TamperRights =
        FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.WriteAttributes
        | FileSystemRights.WriteExtendedAttributes | FileSystemRights.Delete
        | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;

    /// <summary>
    /// Rights that must not be granted to untrusted identities on the vendor folder (<c>Otools.net</c>):
    /// with them a user could rename the data folder away and put a forged one in its place.
    /// Creating new sub-folders stays allowed so sibling Otools.net apps keep working.
    /// </summary>
    public const FileSystemRights VendorTamperRights =
        FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles
        | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;

    private static readonly SecurityIdentifier _system = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier _administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier _creatorOwner = new(WellKnownSidType.CreatorOwnerSid, null);

    /// <summary>NT SERVICE\TrustedInstaller.</summary>
    private static readonly SecurityIdentifier _trustedInstaller =
        new("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464");

    private static readonly SecurityIdentifier[] _broadGroups =
    [
        new(WellKnownSidType.BuiltinUsersSid, null),
        new(WellKnownSidType.AuthenticatedUserSid, null),
        new(WellKnownSidType.WorldSid, null),
        new(WellKnownSidType.InteractiveSid, null),
    ];

    private readonly HashSet<SecurityIdentifier> _trusted;

    public DataFolderTrust(SecurityIdentifier repairOwner)
    {
        RepairOwner = repairOwner;
        _trusted = [_system, _administrators, _trustedInstaller, repairOwner];
    }

    /// <summary>SYSTEM owns repaired objects. Only valid inside the LocalSystem service.</summary>
    public static DataFolderTrust Default { get; } = new(_system);

    /// <summary>The identity set as owner of anything the guard repairs. Always trusted.</summary>
    public SecurityIdentifier RepairOwner { get; }

    public bool IsTrusted(IdentityReference? identity) => identity is SecurityIdentifier sid && _trusted.Contains(sid);

    public static bool IsCreatorOwner(IdentityReference identity) => _creatorOwner.Equals(identity);

    /// <summary>Users, Authenticated Users, Everyone, Interactive: groups the vendor folder may keep (minus tamper rights).</summary>
    public static bool IsBroadGroup(IdentityReference identity) => _broadGroups.Any(group => group.Equals(identity));

    /// <summary>
    /// Problems with <paramref name="security"/>: an untrusted owner (owners can always rewrite the ACL)
    /// or an allow entry that gives an untrusted identity any of <paramref name="dangerousRights"/>.
    /// </summary>
    public IReadOnlyList<string> Inspect(FileSystemSecurity security, FileSystemRights dangerousRights)
    {
        ArgumentNullException.ThrowIfNull(security);
        var issues = new List<string>();
        var owner = security.GetOwner(typeof(SecurityIdentifier));
        if (!IsTrusted(owner))
        {
            issues.Add($"owned by {owner?.Value ?? "nobody"}");
        }

        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (GrantsUntrusted(rule, dangerousRights))
            {
                issues.Add($"{rule.IdentityReference.Value} has {rule.FileSystemRights & dangerousRights}");
            }
        }

        return issues;
    }

    private bool GrantsUntrusted(FileSystemAccessRule rule, FileSystemRights dangerousRights) =>
        rule.AccessControlType == AccessControlType.Allow
        && !rule.PropagationFlags.HasFlag(PropagationFlags.InheritOnly)
        && (rule.FileSystemRights & dangerousRights) != 0
        && !IsTrusted(rule.IdentityReference);
}
