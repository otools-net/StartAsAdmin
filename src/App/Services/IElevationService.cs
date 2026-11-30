namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Restarting the app with administrator rights (the only place the app asks for UAC).</summary>
public interface IElevationService
{
    bool IsElevated { get; }

    /// <summary>Starts an elevated copy and closes this one. Returns false when the user cancelled the UAC prompt.</summary>
    bool RestartElevated(StartAction startAction);
}
