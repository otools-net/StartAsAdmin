using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Reads boot durations measured by Windows.</summary>
public interface IBootPerformanceReader
{
    /// <summary>Most recent boots first. Returns an empty list when the log cannot be read.</summary>
    IReadOnlyList<BootRecord> GetRecentBoots(int maxCount);
}
