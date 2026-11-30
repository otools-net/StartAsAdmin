using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Reads and changes startup entries of one kind (registry, Startup folder or Task Scheduler).</summary>
public interface IStartupSourceProvider
{
    StartupSourceKind Kind { get; }

    /// <summary>Returns every entry this provider can see. Locations that cannot be read are skipped.</summary>
    IReadOnlyList<StartupEntry> GetEntries();

    /// <summary>Enables or disables the entry the same way Task Manager does.</summary>
    void SetEnabled(StartupEntry entry, bool enabled);

    /// <summary>Removes the entry permanently.</summary>
    void Delete(StartupEntry entry);
}
