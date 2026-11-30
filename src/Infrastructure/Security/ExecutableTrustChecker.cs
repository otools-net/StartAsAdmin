using System.Security.AccessControl;
using System.Security.Principal;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>
/// Flags tasks a standard user could change. The service starts programs as an administrator, so a
/// user-writable exe (or folder), a user-writable script handed to a trusted interpreter such as
/// <c>cmd.exe /c C:\Users\x\run.bat</c>, or a user-writable working folder (DLL search) would each be a
/// privilege-escalation hole.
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

    public ExecutableTrustReport Check(ManagedTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        var issues = new List<string>(CheckExecutable(task.ExecutablePath).Issues);
        var warnings = new List<string>();
        var isScriptHost = ProgramKinds.IsScriptHost(task.ExecutablePath);
        if (isScriptHost)
        {
            warnings.Add(UiText.Format(InfrastructureStrings.Trust_ScriptHost, Path.GetFileName(task.ExecutablePath)));
        }

        CheckArguments(task.Arguments, isScriptHost, issues, warnings);
        CheckWorkingDirectory(task, issues);
        return new ExecutableTrustReport(issues.Count == 0, issues, warnings);
    }

    public IReadOnlyList<FilePin> Pin(ManagedTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return FilePinning.Pin(task);
    }

    public PinCheck VerifyPins(ManagedTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return FilePinning.Verify(task);
    }

    /// <summary>Checks only the program file and its folder.</summary>
    public static ExecutableTrustReport CheckExecutable(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
        {
            return new ExecutableTrustReport(false, [InfrastructureStrings.Trust_ProgramMissing]);
        }

        var issues = new List<string>();
        InspectFileAndFolder(executablePath, issues);
        return new ExecutableTrustReport(issues.Count == 0, issues);
    }

    /// <summary>
    /// Code files, and anything given to a script host, block the task when a user could change them.
    /// Other files (a log or config path) only warn: the program reads them, it does not run them.
    /// </summary>
    private static void CheckArguments(string arguments, bool isScriptHost, List<string> issues, List<string> warnings)
    {
        var references = CommandLineReferences.Parse(arguments);
        foreach (var path in references.NetworkPaths)
        {
            issues.Add(UiText.Format(InfrastructureStrings.Trust_NetworkPath, path));
        }

        if (isScriptHost)
        {
            issues.AddRange(references.Urls.Select(url => UiText.Format(InfrastructureStrings.Trust_InternetCode, url)));
        }

        foreach (var path in references.LocalPaths)
        {
            var findings = InspectReference(path);
            var target = isScriptHost || ProgramKinds.IsCodeFile(path) ? issues : warnings;
            target.AddRange(findings.Select(finding => UiText.Format(InfrastructureStrings.Trust_ArgumentFinding, path, finding)));
        }
    }

    /// <summary>Windows also looks for DLLs in the working folder, so an explicit one must be admin-only too.</summary>
    private static void CheckWorkingDirectory(ManagedTask task, List<string> issues)
    {
        if (string.IsNullOrWhiteSpace(task.WorkingDirectory)
            || string.Equals(Path.TrimEndingDirectorySeparator(task.WorkingDirectory),
                Path.GetDirectoryName(task.ExecutablePath), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        issues.AddRange(InspectReference(task.WorkingDirectory).Select(finding => UiText.Format(InfrastructureStrings.Trust_WorkingFolderFinding, finding)));
    }

    /// <summary>
    /// A file: the file and its folder. A folder: the folder. A path that does not exist yet: the
    /// nearest existing folder, because a user who can create files there can create this one.
    /// </summary>
    private static List<string> InspectReference(string path)
    {
        try
        {
            return InspectExistingOrParent(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return [UiText.Format(InfrastructureStrings.Trust_PermissionsUnreadable, ex.Message)];
        }
    }

    private static List<string> InspectExistingOrParent(string path)
    {
        var issues = new List<string>();
        if (File.Exists(path))
        {
            InspectFileAndFolder(path, issues);
        }
        else if (Directory.Exists(path))
        {
            Inspect(new DirectoryInfo(path).GetAccessControl(), path, issues);
        }
        else if (NearestExistingFolder(path) is { } folder)
        {
            var before = issues.Count;
            Inspect(new DirectoryInfo(folder).GetAccessControl(), folder, issues);
            if (issues.Count > before)
            {
                issues.Insert(before, UiText.Format(InfrastructureStrings.Trust_PathCanBeCreated, path));
            }
        }

        return issues;
    }

    private static string? NearestExistingFolder(string path)
    {
        var folder = Path.GetDirectoryName(path);
        while (folder is not null && !Directory.Exists(folder))
        {
            folder = Path.GetDirectoryName(folder);
        }

        return folder;
    }

    private static void InspectFileAndFolder(string filePath, List<string> issues)
    {
        Inspect(new FileInfo(filePath).GetAccessControl(), filePath, issues);
        var folder = Path.GetDirectoryName(filePath);
        if (folder is not null)
        {
            Inspect(new DirectoryInfo(folder).GetAccessControl(), folder, issues);
        }
    }

    private static void Inspect(FileSystemSecurity security, string target, List<string> issues)
    {
        if (security.GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier owner && !IsTrusted(owner))
        {
            issues.Add(UiText.Format(InfrastructureStrings.Trust_UntrustedOwner, DisplayName(owner), target));
        }

        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (GrantsWriteToUntrusted(rule))
            {
                issues.Add(UiText.Format(InfrastructureStrings.Trust_UntrustedWriter, DisplayName(rule.IdentityReference), target));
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
