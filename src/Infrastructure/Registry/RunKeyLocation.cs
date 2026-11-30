using Microsoft.Win32;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Registry;

/// <summary>One Run/RunOnce registry key and the StartupApproved key that controls it.</summary>
/// <param name="Hive">Base hive (Users for per-user keys, LocalMachine for machine keys).</param>
/// <param name="KeyPath">Path of the Run key below the hive (for HKU it starts with the user SID).</param>
/// <param name="ApprovedKeyPath">StartupApproved key path, or null when entries cannot be disabled (RunOnce).</param>
/// <param name="Scope">Current user or all users.</param>
/// <param name="Is32Bit">True for WOW6432Node keys.</param>
public sealed record RunKeyLocation(
    RegistryHive Hive,
    string KeyPath,
    string? ApprovedKeyPath,
    StartupScope Scope,
    bool Is32Bit)
{
    /// <summary>Readable full path, also used as <see cref="StartupEntry.Location"/>.</summary>
    public string DisplayPath => $"{HiveName}\\{KeyPath}";

    private string HiveName => Hive switch
    {
        RegistryHive.LocalMachine => "HKLM",
        RegistryHive.CurrentUser => "HKCU",
        RegistryHive.Users => "HKU",
        _ => Hive.ToString(),
    };

    /// <summary>Opens the base hive in the 64-bit view (WOW6432Node paths are explicit).</summary>
    public RegistryKey OpenBaseKey() => RegistryKey.OpenBaseKey(Hive, RegistryView.Registry64);
}
