using System.ComponentModel;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>Enables the privileges LocalSystem holds but keeps disabled by default.</summary>
public static class ServicePrivileges
{
    /// <summary>
    /// Needed by CreateProcessAsUser (assign token, quota), LoadUserProfile (backup, restore) and the
    /// data folder guard (take ownership of objects a standard user created).
    /// </summary>
    public static IReadOnlyList<string> Required { get; } =
    [
        "SeTcbPrivilege",
        "SeAssignPrimaryTokenPrivilege",
        "SeIncreaseQuotaPrivilege",
        "SeBackupPrivilege",
        "SeRestorePrivilege",
        "SeTakeOwnershipPrivilege",
    ];

    /// <summary>Enables every required privilege. Returns the names that could not be enabled.</summary>
    public static IReadOnlyList<string> EnableRequired()
    {
        var failed = new List<string>();
        foreach (var privilege in Required)
        {
            try
            {
                TokenOperations.EnablePrivilege(privilege);
            }
            catch (Win32Exception)
            {
                failed.Add(privilege);
            }
        }

        return failed;
    }
}
