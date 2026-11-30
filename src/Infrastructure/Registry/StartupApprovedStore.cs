using Microsoft.Win32;

namespace Otools.Net.StartAsAdmin.Infrastructure.Registry;

/// <summary>Reads and writes StartupApproved values (shared by Run keys and Startup folders).</summary>
internal static class StartupApprovedStore
{
    public static bool IsEnabled(RegistryKey baseKey, string? approvedKeyPath, string valueName)
    {
        if (approvedKeyPath is null)
        {
            return true;
        }

        using var approvedKey = baseKey.OpenSubKey(approvedKeyPath);
        return StartupApprovedValue.Parse(approvedKey?.GetValue(valueName) as byte[]).IsEnabled;
    }

    public static void SetEnabled(RegistryKey baseKey, string approvedKeyPath, string valueName, bool enabled, DateTime nowUtc)
    {
        using var approvedKey = baseKey.CreateSubKey(approvedKeyPath, writable: true);
        var value = enabled ? StartupApprovedValue.Enabled : StartupApprovedValue.Disabled(nowUtc);
        approvedKey.SetValue(valueName, value.ToBytes(), RegistryValueKind.Binary);
    }

    public static void Remove(RegistryKey baseKey, string? approvedKeyPath, string valueName)
    {
        if (approvedKeyPath is null)
        {
            return;
        }

        using var approvedKey = baseKey.OpenSubKey(approvedKeyPath, writable: true);
        approvedKey?.DeleteValue(valueName, throwOnMissingValue: false);
    }
}
