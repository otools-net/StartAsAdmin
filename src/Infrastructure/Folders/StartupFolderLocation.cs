using Microsoft.Win32;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Folders;

/// <summary>A Startup folder plus the StartupApproved key that enables/disables its items.</summary>
/// <param name="FolderPath">Full path of the Startup folder.</param>
/// <param name="Scope">Current user or all users.</param>
/// <param name="ApprovedHive">Hive of the StartupApproved key.</param>
/// <param name="ApprovedKeyPath">StartupApproved\StartupFolder key path below the hive.</param>
public sealed record StartupFolderLocation(
    string FolderPath,
    StartupScope Scope,
    RegistryHive ApprovedHive,
    string ApprovedKeyPath)
{
    public RegistryKey OpenApprovedBaseKey() => RegistryKey.OpenBaseKey(ApprovedHive, RegistryView.Registry64);
}
