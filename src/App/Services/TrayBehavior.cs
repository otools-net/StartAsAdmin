using Otools.Net.StartAsAdmin.App.Resources;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// Decides when the main window hides in the notification area instead of minimizing or closing (Settings →
/// <i>Minimize to the notification area</i>, <i>Close to the notification area</i>) and shows the icon meanwhile.
/// The settings are read at each event, so a change in Settings applies at once.
/// </summary>
/// <remarks>The icon is a DI singleton: the host disposes it when the app exits.</remarks>
public sealed class TrayBehavior(ISettingsService settings, ITrayIcon icon)
{
    private bool _exitRequested;
    private bool _hintShown;

    /// <summary>Click on the icon, its hint or its "Open" item: the window should come back.</summary>
    public event EventHandler? OpenRequested
    {
        add => icon.OpenRequested += value;
        remove => icon.OpenRequested -= value;
    }

    /// <summary>"Exit" in the icon's menu: the app should really close.</summary>
    public event EventHandler? ExitRequested
    {
        add => icon.ExitRequested += value;
        remove => icon.ExitRequested -= value;
    }

    /// <summary>True while the window is hidden and the icon is shown.</summary>
    public bool IsInTray { get; private set; }

    public bool ShouldHideOnMinimize() => settings.Current.MinimizeToTray;

    /// <summary>False once the user chose Exit: then the window closes even with "close to the notification area".</summary>
    public bool ShouldHideOnClose() => !_exitRequested && settings.Current.CloseToTray;

    /// <summary>Marks the next close as a real exit.</summary>
    public void RequestExit() => _exitRequested = true;

    /// <summary>
    /// Call after hiding the window. The first time the window is <i>closed</i> to the notification area, a hint
    /// says that the app is still running and how to quit, so the user is not left wondering where it went.
    /// </summary>
    public void EnterTray(bool closed)
    {
        icon.Show();
        IsInTray = true;
        if (closed && !_hintShown)
        {
            _hintShown = true;
            icon.ShowHint(Strings.Tray_StillRunningTitle, Strings.Tray_StillRunningMessage);
        }
    }

    /// <summary>Call when the window is shown again.</summary>
    public void LeaveTray()
    {
        icon.Hide();
        IsInTray = false;
    }
}
