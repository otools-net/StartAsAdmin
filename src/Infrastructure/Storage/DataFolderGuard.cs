using System.Globalization;
using System.Security.AccessControl;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>
/// Makes sure no standard user owns or can change anything the service reads, before it reads it.
/// Replacing the ACL is not enough: an owner can always rewrite the ACL, and <c>%ProgramData%</c>
/// lets any user create (and so own) <c>Otools.net\StartAsAdmin</c> before the service is installed.
/// When the task list could have been written by such a user it is moved aside (quarantined) so the
/// service starts nothing from it. See <c>agents/decisions/ADR-004-data-folder-integrity.md</c>.
/// </summary>
public sealed class DataFolderGuard(DataDirectory data, DataFolderTrust trust)
{
    private const string QuarantineStampFormat = "yyyyMMdd-HHmmss";

    /// <summary>Checks and repairs the data folder tree. Call before anything opens a file in it.</summary>
    public DataFolderReport Secure(DateTimeOffset now)
    {
        var findings = new List<string>();
        var compromised = SecureVendorFolder(findings);
        compromised |= SecureRestrictedFolder(data.RootPath, allowAdministrators: true, findings);
        compromised |= SecureChildren(new DirectoryInfo(data.RootPath), findings);
        SecureRestrictedFolder(data.SecureFolder, allowAdministrators: false, findings);
        SecureChildren(new DirectoryInfo(data.SecureFolder), findings);
        compromised |= SealBroken(findings);

        var quarantined = compromised ? Quarantine(now, findings) : null;
        if (quarantined is not null)
        {
            new TaskListSeal(data.TaskSealFile).Clear();
        }

        return new DataFolderReport(findings, quarantined);
    }

    /// <summary>The list does not match the hash only SYSTEM can write: it was changed outside the service.</summary>
    private bool SealBroken(List<string> findings)
    {
        var seal = new TaskListSeal(data.TaskSealFile);
        if (!File.Exists(data.TasksFile) || !seal.IsPresent || seal.Matches(File.ReadAllBytes(data.TasksFile)))
        {
            return false;
        }

        findings.Add($"{data.TasksFile}: does not match its seal; it was changed outside StartAsAdmin.");
        return true;
    }

    /// <summary>
    /// Returns true when the vendor folder was a link: the data folder then lived somewhere a user picked.
    /// An untrusted owner alone does not compromise the task list: a swapped-in data folder would be
    /// owned by that user and is caught one level down.
    /// </summary>
    private bool SecureVendorFolder(List<string> findings)
    {
        if (data.VendorFolder is not { } vendor)
        {
            return false;
        }

        if (SecurityRepair.IsLink(vendor))
        {
            findings.Add($"{vendor}: was a link to another folder; removed.");
            SecurityRepair.RemoveLink(vendor);
            return true;
        }

        var directory = new DirectoryInfo(vendor);
        if (!directory.Exists)
        {
            return false;
        }

        var issues = InspectOrTakeOver(directory, DataFolderTrust.VendorTamperRights);
        if (issues.Count > 0)
        {
            findings.Add(Describe(vendor, issues));
            var current = (DirectorySecurity)SecurityRepair.TryRead(directory)!;
            directory.SetAccessControl(SecurityRepair.Filter(current, trust.RepairOwner, KeepOnVendorFolder));
        }

        return false;
    }

    /// <summary>Allow entries for untrusted identities lose the rights to delete, re-permission or take over.</summary>
    private FileSystemAccessRule? KeepOnVendorFolder(FileSystemAccessRule rule)
    {
        var identity = rule.IdentityReference;
        if (rule.AccessControlType == AccessControlType.Deny)
        {
            return trust.IsTrusted(identity) ? null : rule;
        }

        if (trust.IsTrusted(identity) || DataFolderTrust.IsCreatorOwner(identity))
        {
            return rule;
        }

        var rights = rule.FileSystemRights & ~DataFolderTrust.VendorTamperRights;
        return DataFolderTrust.IsBroadGroup(identity) && rights != 0
            ? new FileSystemAccessRule(identity, rights, rule.InheritanceFlags, rule.PropagationFlags, AccessControlType.Allow)
            : null;
    }

    /// <summary>Creates or repairs a folder with a protected SYSTEM (+ Administrators) ACL. True when it was not safe.</summary>
    private bool SecureRestrictedFolder(string path, bool allowAdministrators, List<string> findings)
    {
        var compromised = false;
        if (SecurityRepair.IsLink(path))
        {
            findings.Add($"{path}: was a link to another folder; removed.");
            SecurityRepair.RemoveLink(path);
            compromised = true;
        }

        var directory = new DirectoryInfo(path);
        if (directory.Exists)
        {
            var issues = InspectOrTakeOver(directory, DataFolderTrust.TamperRights);
            if (issues.Count > 0)
            {
                findings.Add(Describe(path, issues));
                compromised = true;
            }
        }
        else
        {
            directory.Create();
        }

        SecurityRepair.ApplyRestricted(directory, allowAdministrators, trust.RepairOwner);
        return compromised;
    }

    /// <summary>
    /// Walks the folder without following links. Repaired objects get the parent's ACL back.
    /// True when the task list (or its temp file) or a link was found unsafe.
    /// </summary>
    private bool SecureChildren(DirectoryInfo directory, List<string> findings)
    {
        var compromised = false;
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            if (string.Equals(entry.FullName, data.SecureFolder, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                findings.Add($"{entry.FullName}: link removed.");
                SecurityRepair.RemoveLink(entry.FullName);
                compromised = true;
                continue;
            }

            compromised |= SecureEntry(entry, findings);
            if (entry is DirectoryInfo child)
            {
                compromised |= SecureChildren(child, findings);
            }
        }

        return compromised;
    }

    private bool SecureEntry(FileSystemInfo entry, List<string> findings)
    {
        var issues = InspectOrTakeOver(entry, DataFolderTrust.TamperRights);
        if (issues.Count == 0)
        {
            return false;
        }

        findings.Add(Describe(entry.FullName, issues));
        SecurityRepair.ResetToInherited(entry, trust.RepairOwner);
        return IsTaskList(entry.FullName);
    }

    /// <summary>Issues with the object; when the service cannot even read its ACL it takes ownership first.</summary>
    private IReadOnlyList<string> InspectOrTakeOver(FileSystemInfo entry, FileSystemRights dangerousRights)
    {
        if (SecurityRepair.TryRead(entry) is { } security)
        {
            return trust.Inspect(security, dangerousRights);
        }

        SecurityRepair.TakeOwnership(entry, trust.RepairOwner);
        return ["the service could not read its permissions"];
    }

    private bool IsTaskList(string path) =>
        string.Equals(path, data.TasksFile, StringComparison.OrdinalIgnoreCase)
        || string.Equals(path, TempTasksFile, StringComparison.OrdinalIgnoreCase);

    private string TempTasksFile => data.TasksFile + ".tmp";

    private string? Quarantine(DateTimeOffset now, List<string> findings)
    {
        if (File.Exists(TempTasksFile))
        {
            File.Delete(TempTasksFile);
        }

        if (!File.Exists(data.TasksFile))
        {
            return null;
        }

        var stamp = now.UtcDateTime.ToString(QuarantineStampFormat, CultureInfo.InvariantCulture);
        var target = Path.Combine(data.RootPath, DataDirectory.QuarantinePrefix + stamp);
        var attempt = 0;
        while (File.Exists(target))
        {
            attempt++;
            target = Path.Combine(data.RootPath, $"{DataDirectory.QuarantinePrefix}{stamp}-{attempt}");
        }

        File.Move(data.TasksFile, target);
        findings.Add($"{data.TasksFile}: could have been written by a standard user; moved to {target}.");
        return target;
    }

    private static string Describe(string path, IReadOnlyList<string> issues) => $"{path}: {string.Join("; ", issues)}; repaired.";
}
