using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Keeps the history of task launches for the dashboard.</summary>
public interface ILaunchHistoryStore
{
    /// <summary>Stores the record and returns it with its assigned id.</summary>
    LaunchRecord Add(LaunchRecord record);

    /// <summary>Most recent records first.</summary>
    IReadOnlyList<LaunchRecord> GetRecent(int maxCount);
}
