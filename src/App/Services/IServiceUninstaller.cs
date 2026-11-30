using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Complete uninstall: the service plus everything StartAsAdmin changed on the machine.</summary>
public interface IServiceUninstaller
{
    /// <summary>Startup entries that StartAsAdmin turned off when it took them over (one per entry).</summary>
    Task<IReadOnlyList<StartupEntry>> GetImportedEntriesAsync();

    /// <summary>
    /// Removes the service first (throws if that fails, and then nothing else is changed), then runs the
    /// remaining clean-up steps; a failing step is reported in <see cref="UninstallReport.Problems"/>.
    /// </summary>
    Task<UninstallReport> UninstallAsync(UninstallOptions options, IReadOnlyList<StartupEntry> importedEntries, CancellationToken cancellationToken);
}
