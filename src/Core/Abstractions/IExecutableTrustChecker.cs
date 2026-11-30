using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Detects tasks that a standard user could change (privilege-escalation risk).</summary>
public interface IExecutableTrustChecker
{
    /// <summary>
    /// Checks the program, the files its arguments name, and an explicit working folder. Called when a
    /// task is reviewed and again right before every launch.
    /// </summary>
    ExecutableTrustReport Check(ManagedTask task);

    /// <summary>
    /// Hashes the files a task runs (the program, plus scripts and libraries in its arguments). Used when an
    /// administrator allows a task from an unsafe location, so a later swap of those files is detected.
    /// </summary>
    IReadOnlyList<FilePin> Pin(ManagedTask task);

    /// <summary>Opens the pinned files, compares their hashes and keeps them locked until the result is disposed.</summary>
    PinCheck VerifyPins(ManagedTask task);
}
