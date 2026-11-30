using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Opens the configuration wizards as modal windows.</summary>
public interface IWizardService
{
    /// <summary>Runs the first-run wizard. Returns true when it was completed.</summary>
    /// <param name="resumeAfterElevation">True right after the elevated restart: continue at the elevation step.</param>
    bool ShowFirstRun(bool resumeAfterElevation = false);

    /// <summary>
    /// Creates or edits a managed task. <paramref name="sourceEntry"/> pre-fills the wizard from an existing
    /// startup entry ("Move to StartAsAdmin"). Returns the saved task, or null when cancelled.
    /// </summary>
    ManagedTask? ShowTaskEditor(ManagedTask? existing, StartupEntry? sourceEntry);
}
