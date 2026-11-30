using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>
/// Deletes a folder tree even where the ACL shuts Administrators out (the SYSTEM-only <c>secure</c>
/// folder made by <see cref="SecureDirectory"/>). Only used by an elevated app on uninstall, after the
/// service is stopped: Administrators may take ownership of any object, and the owner may rewrite the ACL.
/// </summary>
public static class RestrictedFolderDeleter
{
    private const string TakeOwnershipPrivilege = "SeTakeOwnershipPrivilege";

    private static readonly SecurityIdentifier _administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);

    /// <summary>Deletes <paramref name="path"/> and everything in it. Does nothing when it does not exist.</summary>
    public static void Delete(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (UnauthorizedAccessException)
        {
            TokenOperations.EnablePrivilege(TakeOwnershipPrivilege);
            GrantAdministratorsRecursively(new DirectoryInfo(path));
            Directory.Delete(path, recursive: true);
        }
    }

    private static void GrantAdministratorsRecursively(DirectoryInfo directory)
    {
        // Owner first (needs the privilege), then the ACL (allowed because we now own it); only then
        // can the folder's content be listed.
        var owner = new DirectorySecurity();
        owner.SetOwner(_administrators);
        directory.SetAccessControl(owner);
        var access = new DirectorySecurity();
        access.AddAccessRule(new FileSystemAccessRule(_administrators, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        directory.SetAccessControl(access);

        foreach (var file in directory.EnumerateFiles())
        {
            GrantAdministrators(file);
        }

        foreach (var child in directory.EnumerateDirectories())
        {
            GrantAdministratorsRecursively(child);
        }
    }

    private static void GrantAdministrators(FileInfo file)
    {
        var owner = new FileSecurity();
        owner.SetOwner(_administrators);
        file.SetAccessControl(owner);
        var access = new FileSecurity();
        access.AddAccessRule(new FileSystemAccessRule(_administrators, FileSystemRights.FullControl, AccessControlType.Allow));
        file.SetAccessControl(access);
        file.Attributes = FileAttributes.Normal;
    }
}
