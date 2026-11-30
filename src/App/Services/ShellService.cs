using System.Diagnostics;
using Microsoft.Win32;
using Otools.Net.StartAsAdmin.App.Resources;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Explorer and file dialogs.</summary>
public sealed class ShellService : IShellService
{
    public void ShowInExplorer(string path)
    {
        var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        var arguments = File.Exists(path) ? $"/select,\"{path}\"" : $"\"{path}\"";
        Process.Start(new ProcessStartInfo(explorer, arguments) { UseShellExecute = false });
    }

    public string? PickExecutable(string? initialPath)
    {
        var dialog = new OpenFileDialog
        {
            Title = Strings.Shell_PickProgramTitle,
            Filter = $"{Strings.Shell_FilterPrograms} (*.exe;*.bat;*.cmd)|*.exe;*.bat;*.cmd|{Strings.Shell_FilterAllFiles} (*.*)|*.*",
            CheckFileExists = true,
        };
        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(Path.GetDirectoryName(initialPath)))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(initialPath);
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
