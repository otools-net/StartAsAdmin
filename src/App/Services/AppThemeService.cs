using System.Windows;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Theme switching through WPF-UI's theme manager.</summary>
public sealed class AppThemeService : IAppThemeService
{
    public void Apply(AppThemePreference preference)
    {
        var mainWindow = Application.Current?.MainWindow;
        if (preference == AppThemePreference.System)
        {
            ApplicationThemeManager.ApplySystemTheme(true);
            if (mainWindow is not null)
            {
                SystemThemeWatcher.Watch(mainWindow, WindowBackdropType.Mica, true);
            }

            return;
        }

        if (mainWindow is not null)
        {
            SystemThemeWatcher.UnWatch(mainWindow);
        }

        var theme = preference == AppThemePreference.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light;
        ApplicationThemeManager.Apply(theme, WindowBackdropType.Mica, true);
    }
}
