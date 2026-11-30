using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Runs the (blocking) registry/file/Task Scheduler work off the UI thread.</summary>
public sealed class StartupCatalogAdapter(StartupEntryCatalog catalog) : IStartupCatalog
{
    public Task<StartupCatalogResult> GetAllAsync() => Task.Run(catalog.GetAll);

    public Task SetEnabledAsync(StartupEntry entry, bool enabled) => Task.Run(() => catalog.SetEnabled(entry, enabled));

    public Task<string> DeleteAsync(StartupEntry entry) => Task.Run(() => catalog.Delete(entry));
}
