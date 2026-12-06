namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>The app's icon in the notification area, shown while the main window is hidden there.</summary>
public interface ITrayIcon : IDisposable
{
    /// <summary>The user clicked the icon, its hint or "Open StartAsAdmin" in its menu.</summary>
    event EventHandler? OpenRequested;

    /// <summary>The user chose "Exit" in the icon's menu.</summary>
    event EventHandler? ExitRequested;

    void Show();

    void Hide();

    /// <summary>A short notification next to the icon (Windows 10/11 show it as a toast).</summary>
    void ShowHint(string title, string text);
}
