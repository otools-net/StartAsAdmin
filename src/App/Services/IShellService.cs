namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Opening things in Windows Explorer and other shell actions.</summary>
public interface IShellService
{
    /// <summary>Opens Explorer with the file selected (or the folder itself).</summary>
    void ShowInExplorer(string path);

    /// <summary>Asks the user for an executable. Returns null when cancelled.</summary>
    string? PickExecutable(string? initialPath);
}
