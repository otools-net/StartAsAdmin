using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>
/// Flags executables a standard user could replace. The service starts programs as an administrator,
/// so a user-writable exe (or folder) would be a privilege-escalation hole.
/// </summary>
public sealed class ExecutableTrustChecker : IExecutableTrustChecker
{
    private const FileSystemRights DangerousRights =
        FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.Delete
        | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;

    private static readonly HashSet<string> _trustedSids = new(StringComparer.OrdinalIgnoreCase)
    {
        "S-1-5-18", // SYSTEM
        "S-1-5-32-544", // BUILTIN\Administrators
        "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464", // NT SERVICE\TrustedInstaller
        "S-1-3-0", // CREATOR OWNER (only on inherit-only entries)
    };

    public ExecutableTrustReport Check(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
        {
            return new ExecutableTrustReport(false, ["The program file does not exist."]);
        }

        var issues = new List<string>();
        Inspect(new FileInfo(executablePath).GetAccessControl(), executablePath, issues);
        var folder = Path.GetDirectoryName(executablePath);
        if (folder is not null)
        {
            Inspect(new DirectoryInfo(folder).GetAccessControl(), folder, issues);
        }

        return new ExecutableTrustReport(issues.Count == 0, issues);
    }

    private static void Inspect(FileSystemSecurity security, string target, List<string> issues)
    {
        if (security.GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier owner && !IsTrusted(owner))
        {
            issues.Add($"{DisplayName(owner)} owns '{target}' and can change its permissions.");
        }

        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (GrantsWriteToUntrusted(rule))
            {
                issues.Add($"{DisplayName(rule.IdentityReference)} can modify '{target}'.");
            }
        }
    }

    private static bool GrantsWriteToUntrusted(FileSystemAccessRule rule) =>
        rule.AccessControlType == AccessControlType.Allow
        && !rule.PropagationFlags.HasFlag(PropagationFlags.InheritOnly)
        && (rule.FileSystemRights & DangerousRights) != 0
        && !IsTrusted(rule.IdentityReference);

    private static bool IsTrusted(IdentityReference identity) => _trustedSids.Contains(identity.Value);

    private static string DisplayName(IdentityReference identity)
    {
        try
        {
            return identity.Translate(typeof(NTAccount)).Value;
        }
        catch (IdentityNotMappedException)
        {
            return identity.Value;
        }
    }
}
