namespace Otools.Net.StartAsAdmin.Infrastructure.Folders;

/// <summary>Reads the target of a <c>.lnk</c> shortcut.</summary>
public interface IShortcutResolver
{
    /// <summary>Returns the target path and arguments, or null when the shortcut cannot be read.</summary>
    (string TargetPath, string Arguments)? TryResolve(string shortcutPath);
}
