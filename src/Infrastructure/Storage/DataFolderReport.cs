namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>What <see cref="DataFolderGuard"/> found and repaired.</summary>
/// <param name="Findings">One line per object that was not secure (already repaired).</param>
/// <param name="QuarantinedTasksFile">Where the untrusted task list was moved, or null when it was kept.</param>
public sealed record DataFolderReport(IReadOnlyList<string> Findings, string? QuarantinedTasksFile)
{
    public bool IsClean => Findings.Count == 0;
}
