using System.Diagnostics;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>
/// Deletes the Program Files copy on uninstall. A running program cannot delete its own folder, so when
/// the app runs from there a hidden PowerShell waits for it to exit and deletes the folder then.
/// </summary>
public static class InstallFolderRemover
{
    private const int DeleteAttempts = 5;
    private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(1);

    /// <summary>Removes <paramref name="installFolder"/> and its parent when that ends up empty.</summary>
    /// <param name="installFolder">Folder to delete.</param>
    /// <param name="runningFrom">Folder of the running app (<see cref="AppContext.BaseDirectory"/>).</param>
    /// <param name="cancellationToken">Stops waiting between delete attempts.</param>
    public static async Task<InstallFolderRemoval> RemoveAsync(string installFolder, string runningFrom, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(installFolder))
        {
            return InstallFolderRemoval.NotPresent;
        }

        if (IsSameOrInside(runningFrom, installFolder))
        {
            StartDeferredDelete(Environment.ProcessId, installFolder);
            return InstallFolderRemoval.AfterExit;
        }

        await DeleteWithRetriesAsync(installFolder, cancellationToken).ConfigureAwait(false);
        DeleteIfEmpty(Path.GetDirectoryName(Path.GetFullPath(installFolder).TrimEnd('\\')));
        return InstallFolderRemoval.Removed;
    }

    public static bool IsSameOrInside(string path, string folder)
    {
        var full = Path.GetFullPath(path).TrimEnd('\\') + '\\';
        var root = Path.GetFullPath(folder).TrimEnd('\\') + '\\';
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>PowerShell script that waits for <paramref name="processId"/> and deletes the folder. Public for tests.</summary>
    public static string BuildDeferredDeleteScript(int processId, string installFolder)
    {
        var folder = Quote(Path.GetFullPath(installFolder).TrimEnd('\\'));
        return $"Wait-Process -Id {processId} -ErrorAction SilentlyContinue; " +
               $"Remove-Item -LiteralPath {folder} -Recurse -Force -ErrorAction SilentlyContinue; " +
               $"$parent = Split-Path -LiteralPath {folder}; " +
               "if (-not (Get-ChildItem -LiteralPath $parent -Force)) { Remove-Item -LiteralPath $parent -Force }";
    }

    private static void StartDeferredDelete(int processId, string installFolder)
    {
        // Full path: the elevated app must never pick up a powershell.exe from the PATH or current folder.
        var powerShell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        // Not the app's working folder: the Start menu shortcut starts the app *inside* the install folder, and a
        // process whose current folder is in there keeps that folder from being deleted.
        var startInfo = new ProcessStartInfo(powerShell)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Environment.SystemDirectory,
        };
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", BuildDeferredDeleteScript(processId, installFolder) })
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start PowerShell to remove the program folder.");
    }

    /// <summary>The service process can hold its files for a moment after it reports "stopped".</summary>
    private static async Task DeleteWithRetriesAsync(string folder, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt < DeleteAttempts; attempt++)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(_retryDelay, cancellationToken).ConfigureAwait(false);
            }
        }

        // Last attempt: let the error reach the caller.
        Directory.Delete(folder, recursive: true);
    }

    private static void DeleteIfEmpty(string? folder)
    {
        if (folder is not null && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Directory.Delete(folder);
        }
    }

    private static string Quote(string value) => $"'{value.Replace("'", "''", StringComparison.Ordinal)}'";
}
