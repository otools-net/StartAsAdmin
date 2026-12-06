using Otools.Net.StartAsAdmin.App.Resources;
using Forms = System.Windows.Forms;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// <see cref="ITrayIcon"/> with WinForms' <see cref="Forms.NotifyIcon"/> (WPF has no notification-area API). Created on
/// first use, on the UI thread: its hidden message window is served by the WPF dispatcher's message loop.
/// </summary>
internal sealed class NotifyTrayIcon : ITrayIcon
{
    /// <summary>Only a hint: Windows 10/11 use the accessibility setting "Dismiss notifications after".</summary>
    private const int HintTimeoutMilliseconds = 5_000;

    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ContextMenuStrip? _menu;
    private System.Drawing.Icon? _icon;

    public event EventHandler? OpenRequested;

    public event EventHandler? ExitRequested;

    public void Show() => GetOrCreate().Visible = true;

    public void Hide()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
        }
    }

    public void ShowHint(string title, string text) =>
        GetOrCreate().ShowBalloonTip(HintTimeoutMilliseconds, title, text, Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }

        _menu?.Dispose();
        _icon?.Dispose();
    }

    private Forms.NotifyIcon GetOrCreate()
    {
        if (_notifyIcon is not null)
        {
            return _notifyIcon;
        }

        _icon = AppIcon.LoadSmall();
        _menu = new Forms.ContextMenuStrip();
        _menu.Items.Add(Strings.Tray_Open, null, (_, _) => RaiseOpen());
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(Strings.Tray_Exit, null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        _notifyIcon = new Forms.NotifyIcon { Icon = _icon, Text = "StartAsAdmin", ContextMenuStrip = _menu };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                RaiseOpen();
            }
        };
        _notifyIcon.BalloonTipClicked += (_, _) => RaiseOpen();
        return _notifyIcon;
    }

    private void RaiseOpen() => OpenRequested?.Invoke(this, EventArgs.Empty);
}
