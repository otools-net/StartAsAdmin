using Microsoft.Win32;

namespace Otools.Net.StartAsAdmin.Infrastructure.Folders;

/// <summary>
/// Resolves folders of a given user by SID. Needed because the elevated app runs as the Admin account,
/// where <see cref="Environment.GetFolderPath(Environment.SpecialFolder)"/> would return the admin's folders.
/// </summary>
public static class UserProfilePaths
{
    private const string ProfileListKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList";
    private const string UserShellFoldersKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders";
    private const string DefaultStartupFolder = @"%USERPROFILE%\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup";

    /// <summary>The per-user Startup folder of <paramref name="userSid"/>.</summary>
    public static string GetStartupFolder(string userSid)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userSid);
        using var users = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64);
        using var shellFolders = users.OpenSubKey($@"{userSid}\{UserShellFoldersKey}");
        var raw = shellFolders?.GetValue("Startup", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
        return ExpandForProfile(raw ?? DefaultStartupFolder, GetProfilePath(userSid));
    }

    /// <summary>The common (all users) Startup folder.</summary>
    public static string GetCommonStartupFolder() => Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);

    /// <summary>The profile folder of <paramref name="userSid"/>, for example <c>C:\Users\jane</c>.</summary>
    public static string GetProfilePath(string userSid)
    {
        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var profile = machine.OpenSubKey($@"{ProfileListKey}\{userSid}");
        var path = profile?.GetValue("ProfileImagePath") as string;
        return path is null
            ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            : Environment.ExpandEnvironmentVariables(path);
    }

    /// <summary>
    /// Expands a raw shell-folder value for another user's profile: %USERPROFILE% and %APPDATA% point to
    /// that user, everything else is expanded with the current environment.
    /// </summary>
    public static string ExpandForProfile(string rawPath, string profilePath)
    {
        var appData = Path.Combine(profilePath, "AppData", "Roaming");
        var userSpecific = rawPath
            .Replace("%USERPROFILE%", profilePath, StringComparison.OrdinalIgnoreCase)
            .Replace("%APPDATA%", appData, StringComparison.OrdinalIgnoreCase);
        return Environment.ExpandEnvironmentVariables(userSpecific);
    }
}
