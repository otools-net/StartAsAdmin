namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Boot timing reported by Windows (Diagnostics-Performance event 100).</summary>
/// <param name="BootTime">When the measured boot happened.</param>
/// <param name="TotalDuration">Whole boot including post-boot (system idle).</param>
/// <param name="MainPathDuration">Time until the desktop appeared.</param>
/// <param name="PostBootDuration">Time from desktop to the system being idle.</param>
public sealed record BootRecord(
    DateTimeOffset BootTime,
    TimeSpan TotalDuration,
    TimeSpan MainPathDuration,
    TimeSpan PostBootDuration);
