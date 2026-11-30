namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Restarting the app with administrator rights (the only place the app asks for UAC).</summary>
public interface IElevationService
{
    bool IsElevated { get; }

    /// <summary>Starts an elevated copy and closes this one. Returns false when the user cancelled the UAC prompt.</summary>
    bool RestartElevated(StartAction startAction);

    /// <summary>Starts a new copy with the same rights (no UAC prompt) and closes this one, after a language change.</summary>
    /// <param name="startAction">What the new copy opens.</param>
    /// <param name="language">The chosen language code, or null for "same as Windows".</param>
    void Restart(StartAction startAction, string? language);
}
