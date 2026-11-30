namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Basic health information returned by the service.</summary>
/// <param name="Version">Service product version.</param>
/// <param name="StartedAt">When the service process started.</param>
/// <param name="TaskCount">Number of managed tasks.</param>
/// <param name="DataDirectory">Folder holding the task list, history and credentials.</param>
/// <param name="QuarantinedTaskLists">
/// Task lists the service moved aside because a standard user could have written them; it starts
/// nothing from them. Empty (or null from an older service) when there is nothing to review.
/// </param>
public sealed record ServiceStatusInfo(
    string Version,
    DateTimeOffset StartedAt,
    int TaskCount,
    string DataDirectory,
    IReadOnlyList<string>? QuarantinedTaskLists = null);
