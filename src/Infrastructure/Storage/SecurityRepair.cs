using System.Security.AccessControl;
using System.Security.Principal;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>
/// Low-level ownership and ACL fixes used by <see cref="DataFolderGuard"/>. Taking ownership needs
/// SeTakeOwnershipPrivilege (or WRITE_OWNER); once we own an object we may rewrite its ACL.
/// </summary>
internal static class SecurityRepair
{
    private const InheritanceFlags ContainerAndObject = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

    /// <summary>
    /// The object's security, or null when the service may not even read it (an attacker-made ACL that
    /// leaves SYSTEM out). Never follows a link: callers handle reparse points first.
    /// </summary>
    public static FileSystemSecurity? TryRead(FileSystemInfo entry)
    {
        try
        {
            return entry is DirectoryInfo directory
                ? directory.GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access)
                : ((FileInfo)entry).GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Writes only the owner (a fresh security object persists just the sections it changed).</summary>
    public static void TakeOwnership(FileSystemInfo entry, SecurityIdentifier owner)
    {
        if (entry is DirectoryInfo directory)
        {
            var security = new DirectorySecurity();
            security.SetOwner(owner);
            directory.SetAccessControl(security);
        }
        else
        {
            var security = new FileSecurity();
            security.SetOwner(owner);
            ((FileInfo)entry).SetAccessControl(security);
        }
    }

    /// <summary>
    /// Drops every explicit entry and turns inheritance back on, so the object gets exactly the parent's
    /// ACL. One explicit full-control entry for <paramref name="owner"/> keeps the DACL non-null.
    /// </summary>
    public static void ResetToInherited(FileSystemInfo entry, SecurityIdentifier owner)
    {
        TakeOwnership(entry, owner);
        if (entry is DirectoryInfo directory)
        {
            var security = new DirectorySecurity();
            security.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                ContainerAndObject, PropagationFlags.None, AccessControlType.Allow));
            security.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);
            directory.SetAccessControl(security);
        }
        else
        {
            var security = new FileSecurity();
            security.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl, AccessControlType.Allow));
            security.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);
            ((FileInfo)entry).SetAccessControl(security);
        }
    }

    /// <summary>Owner + protected ACL from <see cref="SecureDirectory.BuildSecurity"/> (plus the repair owner).</summary>
    public static void ApplyRestricted(DirectoryInfo directory, bool allowAdministrators, SecurityIdentifier owner)
    {
        TakeOwnership(directory, owner);
        var security = SecureDirectory.BuildSecurity(allowAdministrators);
        security.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
            ContainerAndObject, PropagationFlags.None, AccessControlType.Allow));
        directory.SetAccessControl(security);
    }

    /// <summary>
    /// Copy of <paramref name="current"/> as a protected ACL with only the entries <paramref name="keep"/>
    /// returns (it may narrow the rights or drop the entry with null), owned by <paramref name="owner"/>.
    /// </summary>
    public static DirectorySecurity Filter(DirectorySecurity current, SecurityIdentifier owner, Func<FileSystemAccessRule, FileSystemAccessRule?> keep)
    {
        var filtered = new DirectorySecurity();
        filtered.SetOwner(owner);
        filtered.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (FileSystemAccessRule rule in current.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (keep(rule) is { } kept)
            {
                filtered.AddAccessRule(kept);
            }
        }

        return filtered;
    }

    /// <summary>True for symlinks and junctions. Reads the link itself, never its target.</summary>
    public static bool IsLink(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Deletes the link only; the target is left alone.</summary>
    public static void RemoveLink(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.Directory) != 0)
        {
            Directory.Delete(path, recursive: false);
        }
        else
        {
            File.Delete(path);
        }
    }
}
