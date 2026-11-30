namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>
/// Result of checking a task's <see cref="FilePin"/>s right before a launch. While it is not disposed it holds
/// the pinned files open without write or delete sharing, so nobody can swap them between the check and the
/// start of the process.
/// </summary>
public sealed class PinCheck(string? blockReason, IReadOnlyList<IDisposable> heldFiles) : IDisposable
{
    /// <summary>Why the task must not start, or null when every pinned file is unchanged.</summary>
    public string? BlockReason { get; } = blockReason;

    public static PinCheck Blocked(string reason) => new(reason, []);

    public void Dispose()
    {
        foreach (var file in heldFiles)
        {
            file.Dispose();
        }
    }
}
