using System.Runtime.InteropServices;

namespace Otools.Net.StartAsAdmin.Infrastructure.Folders;

/// <summary>Resolves shortcuts through the <c>WScript.Shell</c> COM object (present on every Windows install).</summary>
public sealed class ShellLinkShortcutResolver : IShortcutResolver
{
    private const string ShellProgId = "WScript.Shell";

    public (string TargetPath, string Arguments)? TryResolve(string shortcutPath)
    {
        var shellType = Type.GetTypeFromProgID(ShellProgId);
        if (shellType is null || !File.Exists(shortcutPath))
        {
            return null;
        }

        dynamic? shell = null;
        dynamic? shortcut = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            shortcut = shell!.CreateShortcut(shortcutPath);
            string target = shortcut.TargetPath;
            string arguments = shortcut.Arguments;
            return string.IsNullOrEmpty(target) ? null : (target, arguments);
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            ReleaseComObject(shortcut);
            ReleaseComObject(shell);
        }
    }

    private static void ReleaseComObject(object? comObject)
    {
        if (comObject is not null && Marshal.IsComObject(comObject))
        {
            Marshal.FinalReleaseComObject(comObject);
        }
    }
}
