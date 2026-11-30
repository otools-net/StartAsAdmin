namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>How a managed task is started at logon. Neither mode shows a UAC dialog.</summary>
public enum LaunchMode
{
    /// <summary>Started by the StartAsAdmin service on the user's desktop (windows and tray icons visible).</summary>
    Service,

    /// <summary>Started by Windows Task Scheduler. Apps running as another account have no visible UI.</summary>
    TaskScheduler,
}
