using System.Runtime.InteropServices;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Creates the "StartAsAdmin" shortcut in the all-users Start menu.</summary>
public static class StartMenuShortcut
{
    private const string ShortcutName = "StartAsAdmin.lnk";

    public static string ShortcutPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), ShortcutName);

    /// <summary>Best effort: returns false when the shortcut could not be written.</summary>
    public static bool Create(string targetPath)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
        {
            return false;
        }

        dynamic? shell = null;
        dynamic? shortcut = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            shortcut = shell!.CreateShortcut(ShortcutPath);
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = Path.GetDirectoryName(targetPath);
            shortcut.Description = InfrastructureStrings.Shortcut_Description;
            shortcut.Save();
            return true;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            Release(shortcut);
            Release(shell);
        }
    }

    /// <summary>Removes the shortcut created by <see cref="Create"/>. Returns false when there was none.</summary>
    public static bool Delete() => DeleteAt(ShortcutPath);

    /// <summary>Deletes a shortcut file if it exists. Separate from <see cref="Delete()"/> for tests.</summary>
    public static bool DeleteAt(string shortcutPath)
    {
        if (!File.Exists(shortcutPath))
        {
            return false;
        }

        File.Delete(shortcutPath);
        return true;
    }

    private static void Release(object? comObject)
    {
        if (comObject is not null && Marshal.IsComObject(comObject))
        {
            Marshal.FinalReleaseComObject(comObject);
        }
    }
}
