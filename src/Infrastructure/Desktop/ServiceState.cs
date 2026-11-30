namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>State of the StartAsAdmin Windows service as seen by the app.</summary>
public enum ServiceState
{
    NotInstalled,
    Stopped,
    Starting,
    Running,
    Stopping,
    Unknown,
}
