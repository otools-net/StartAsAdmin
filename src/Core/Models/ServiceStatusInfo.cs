namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Basic health information returned by the service.</summary>
public sealed record ServiceStatusInfo(string Version, DateTimeOffset StartedAt, int TaskCount, string DataDirectory);
