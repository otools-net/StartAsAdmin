using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Existing Windows startup entries of the interactive user (async wrapper for the UI).</summary>
public interface IStartupCatalog
{
    Task<StartupCatalogResult> GetAllAsync();

    Task SetEnabledAsync(StartupEntry entry, bool enabled);

    /// <summary>Deletes the entry and returns the backup file path.</summary>
    Task<string> DeleteAsync(StartupEntry entry);
}
