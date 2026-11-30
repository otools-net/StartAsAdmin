using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.Json;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <inheritdoc cref="IServiceUninstaller"/>
public sealed class ServiceUninstaller(IServiceInstaller installer, IUninstallCleanup cleanup, IStartupCatalog catalog) : IServiceUninstaller
{
    public async Task<IReadOnlyList<StartupEntry>> GetImportedEntriesAsync()
    {
        var tasks = await Task.Run(cleanup.ReadSavedTasks).ConfigureAwait(false);
        return tasks
            .Select(t => t.ImportedFrom)
            .OfType<StartupEntry>()
            .DistinctBy(e => e.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<UninstallReport> UninstallAsync(UninstallOptions options, IReadOnlyList<StartupEntry> importedEntries, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(importedEntries);
        var problems = new List<string>();

        // The service goes first: once it is gone nothing can start the managed tasks, so turning the
        // originals back on cannot make a program start twice.
        var folder = await installer.UninstallAsync(cancellationToken).ConfigureAwait(false);
        var scheduled = await TryAsync(problems, Strings.Uninstall_StepScheduledTasks, 0, () => Task.Run(cleanup.RemoveScheduledTasks, cancellationToken));

        var restored = 0;
        IReadOnlyList<string> missing = [];
        if (options.RestoreStartupEntries && importedEntries.Count > 0)
        {
            (restored, missing) = await TryAsync(problems, Strings.Uninstall_StepRestore, (0, missing), () => RestoreAsync(importedEntries));
        }

        var deleted = options.DeleteData
            && await TryAsync(problems, Strings.Uninstall_StepDeleteData, false, () => Task.Run(() => { cleanup.DeleteData(); return true; }, cancellationToken));

        return new UninstallReport
        {
            InstallFolder = folder,
            ScheduledTasksRemoved = scheduled,
            StartupEntriesRestored = restored,
            MissingStartupEntries = missing,
            DataDeleted = deleted,
            Problems = problems,
        };
    }

    /// <summary>Looks each entry up again: its current state decides what to do, not the copy saved at import time.</summary>
    private async Task<(int Restored, IReadOnlyList<string> Missing)> RestoreAsync(IReadOnlyList<StartupEntry> importedEntries)
    {
        var current = (await catalog.GetAllAsync().ConfigureAwait(false)).Entries
            .ToDictionary(e => e.Id, StringComparer.OrdinalIgnoreCase);
        var restored = 0;
        var missing = new List<string>();
        foreach (var imported in importedEntries)
        {
            if (!current.TryGetValue(imported.Id, out var entry))
            {
                missing.Add(imported.Name);
            }
            else if (!entry.IsEnabled)
            {
                await catalog.SetEnabledAsync(entry, true).ConfigureAwait(false);
                restored++;
            }
        }

        return (restored, missing);
    }

    private static async Task<T> TryAsync<T>(List<string> problems, string step, T fallback, Func<Task<T>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex) when (IsCleanupFailure(ex))
        {
            problems.Add($"{step}: {ex.Message}");
            return fallback;
        }
    }

    private static bool IsCleanupFailure(Exception exception) => exception is IOException or UnauthorizedAccessException
        or InvalidOperationException or Win32Exception or COMException or JsonException or SecurityException;
}
