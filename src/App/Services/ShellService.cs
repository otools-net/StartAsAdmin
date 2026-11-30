using System.Diagnostics;
using Microsoft.Win32;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Explorer and file dialogs.</summary>
public sealed class ShellService : IShellService
{
    private const string ExecutableFilter = "Programs (*.exe;*.bat;*.cmd)|*.exe;*.bat;*.cmd|All files (*.*)|*.*";

    public void ShowInExplorer(string path)
    {
        var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        var arguments = File.Exists(path) ? $"/select,\"{path}\"" : $"\"{path}\"";
        Process.Start(new ProcessStartInfo(explorer, arguments) { UseShellExecute = false });
    }

    public void OpenWebPage(Uri page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (!page.IsAbsoluteUri || page.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("Only https web pages can be opened.", nameof(page));
        }

        // Explorer hands the URL to the default browser. Going through Explorer (instead of ShellExecute from
        // this process) lets the already-running user shell open it, so an elevated app does not normally
        // start the browser as administrator.
        var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        Process.Start(new ProcessStartInfo(explorer, $"\"{page.AbsoluteUri}\"") { UseShellExecute = false });
    }

    public string? PickExecutable(string? initialPath)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose the program to start",
            Filter = ExecutableFilter,
            CheckFileExists = true,
        };
        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(Path.GetDirectoryName(initialPath)))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(initialPath);
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
