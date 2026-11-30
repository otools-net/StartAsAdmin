namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// Which StartAsAdmin.exe "Restart as administrator" should start. A copy in a folder a standard user can
/// write to (Downloads, Desktop) could have been swapped by malware, which would then get the administrator's
/// UAC approval. Once StartAsAdmin is installed, the Program Files copy is elevated instead when the current copy
/// is older or its version is unknown. The same or a newer version elevates the current copy: running a portable
/// exe is how an administrator upgrades or repairs, and a version number proves nothing anyway (whoever swaps the
/// file can stamp any version on it). See ADR-005.
/// </summary>
public static class ElevationTarget
{
    /// <param name="currentPath">The running exe.</param>
    /// <param name="currentIsTrusted">True when only administrators can change the running exe and its folder.</param>
    /// <param name="currentVersion">File version of the running exe, if known.</param>
    /// <param name="installedPath">The installed copy, or null when StartAsAdmin is not installed.</param>
    /// <param name="installedVersion">File version of the installed copy, if known.</param>
    public static string Choose(string currentPath, bool currentIsTrusted, Version? currentVersion, string? installedPath, Version? installedVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currentPath);
        if (currentIsTrusted || installedPath is null || string.Equals(currentPath, installedPath, StringComparison.OrdinalIgnoreCase))
        {
            return currentPath;
        }

        var currentIsNotOlder = currentVersion is not null && (installedVersion is null || currentVersion >= installedVersion);
        return currentIsNotOlder ? currentPath : installedPath;
    }
}
