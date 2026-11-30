using System.Runtime.InteropServices;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Startup;

/// <summary>All startup sources behind one API. Deleting an entry backs it up first.</summary>
public sealed class StartupEntryCatalog(IEnumerable<IStartupSourceProvider> providers, StartupEntryBackup backup)
{
    private readonly Dictionary<StartupSourceKind, IStartupSourceProvider> _providers = providers.ToDictionary(p => p.Kind);

    /// <summary>Reads every source. Sources that fail are reported in <see cref="StartupCatalogResult.Errors"/>.</summary>
    public StartupCatalogResult GetAll()
    {
        var entries = new List<StartupEntry>();
        var errors = new List<string>();
        foreach (var provider in _providers.Values)
        {
            try
            {
                entries.AddRange(provider.GetEntries());
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or COMException or System.Security.SecurityException)
            {
                errors.Add($"{provider.Kind}: {ex.Message}");
            }
        }

        return new StartupCatalogResult(entries.OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList(), errors);
    }

    public void SetEnabled(StartupEntry entry, bool enabled) => ProviderFor(entry).SetEnabled(entry, enabled);

    /// <summary>Saves a backup of the entry, then deletes it. Returns the backup file path.</summary>
    public string Delete(StartupEntry entry)
    {
        var backupPath = backup.Save(entry);
        ProviderFor(entry).Delete(entry);
        return backupPath;
    }

    private IStartupSourceProvider ProviderFor(StartupEntry entry) =>
        _providers.TryGetValue(entry.Source, out var provider)
            ? provider
            : throw new InvalidOperationException($"No provider handles {entry.Source} entries.");
}
