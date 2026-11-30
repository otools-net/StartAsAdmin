using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Core.Resources;

namespace Otools.Net.StartAsAdmin.Core.Security;

/// <summary>Warnings shown before an existing startup entry is turned into an administrator task.</summary>
public static class StartupEntryRisk
{
    /// <summary>
    /// Per-user entries (HKCU Run, the user's Startup folder) can be added by any program the user runs,
    /// including malware that wants an administrator to promote it. Null when the source is admin-only.
    /// </summary>
    public static string? Describe(StartupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Scope == StartupScope.CurrentUser
            ? UiText.Format(CoreStrings.Risk_PerUserSource, entry.Location, entry.Name)
            : null;
    }

    /// <summary>Everything worth saying about <paramref name="entry"/> before it is imported (source, script host).</summary>
    public static IReadOnlyList<string> Warnings(StartupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var warnings = new List<string>();
        if (Describe(entry) is { } source)
        {
            warnings.Add(source);
        }

        var (executable, _) = CommandLineSplitter.Split(entry.Command);
        if (ProgramKinds.IsScriptHost(executable))
        {
            warnings.Add(UiText.Format(CoreStrings.Risk_ScriptHost, Path.GetFileName(executable)));
        }

        return warnings;
    }
}
