#if DEBUG
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Extensions.DependencyInjection;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;
using Otools.Net.StartAsAdmin.App.Views;
using Otools.Net.StartAsAdmin.App.Views.Pages;
using Otools.Net.StartAsAdmin.App.Views.Wizards;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Diagnostics;

/// <summary>
/// Debug-only: <c>StartAsAdmin.exe --screenshots &lt;folder&gt;</c> starts with <see cref="DemoData"/>, renders the
/// main pages and a few wizard steps in the light and the dark theme, saves them as PNG and exits.
/// Used by <c>build/screenshots.ps1</c> to refresh the README pictures.
/// </summary>
internal static class ScreenshotRunner
{
    public const string Switch = "--screenshots";
    private const double Scale = 1.5;
    private const double ShadowMargin = 24;
    private const double CornerRadius = 8;
    private static readonly TimeSpan _renderPause = TimeSpan.FromMilliseconds(1200);
    private static readonly Color _accentColor = Color.FromRgb(0x10, 0x89, 0x3E);

    /// <summary>The output folder, or null when screenshots were not requested.</summary>
    public static string? GetOutputFolder(IReadOnlyList<string> args)
    {
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], Switch, StringComparison.OrdinalIgnoreCase))
            {
                return System.IO.Path.GetFullPath(args[i + 1]);
            }
        }

        return null;
    }

    public static async Task RunAsync(IServiceProvider services, MainWindow mainWindow, string folder)
    {
        Directory.CreateDirectory(folder);
        var themes = services.GetRequiredService<IAppThemeService>();
        foreach (var (preference, suffix) in new[] { (AppThemePreference.Light, "light"), (AppThemePreference.Dark, "dark") })
        {
            themes.Apply(preference);

            // A fixed accent (the icon's green) instead of this PC's Windows accent colour.
            var theme = preference == AppThemePreference.Dark ? Wpf.Ui.Appearance.ApplicationTheme.Dark : Wpf.Ui.Appearance.ApplicationTheme.Light;
            Wpf.Ui.Appearance.ApplicationAccentColorManager.Apply(_accentColor, theme);
            await CapturePagesAsync(mainWindow, folder, suffix);
            await CaptureWizardsAsync(services, folder, suffix);
        }

        Application.Current.Shutdown();
    }

    private static async Task CapturePagesAsync(MainWindow mainWindow, string folder, string suffix)
    {
        var pages = new (Type Page, string Name)[]
        {
            (typeof(DashboardPage), "dashboard"),
            (typeof(ManagedTasksPage), "managed-tasks"),
            (typeof(StartupEntriesPage), "startup-entries"),
            (typeof(SettingsPage), "settings"),
        };
        foreach (var (page, name) in pages)
        {
            mainWindow.Navigate(page);
            await Task.Delay(_renderPause);
            Save(mainWindow, System.IO.Path.Combine(folder, $"{name}-{suffix}.png"));
        }
    }

    private static async Task CaptureWizardsAsync(IServiceProvider services, string folder, string suffix)
    {
        var service = services.GetRequiredService<IStartAsAdminService>();
        var catalog = services.GetRequiredService<IStartupCatalog>();
        var firstRun = new FirstRunWizardViewModel(
            services.GetRequiredService<IElevationService>(),
            services.GetRequiredService<IServiceInstaller>(),
            service,
            catalog,
            services.GetRequiredService<ISettingsService>(),
            services.GetRequiredService<AppSession>());
        await CaptureWizardAsync(firstRun, folder, $"wizard-setup-{{0}}-{suffix}.png");

        var taskWizard = TaskWizardViewModel.Create(
            service, catalog, services.GetRequiredService<IShellService>(), DemoData.Tasks[0], null, DemoData.AdminAccount);
        await CaptureWizardAsync(taskWizard, folder, $"wizard-task-{{0}}-{suffix}.png");
    }

    private static async Task CaptureWizardAsync(WizardViewModel wizard, string folder, string fileNamePattern)
    {
        var window = new WizardWindow(wizard, () => Task.CompletedTask) { Owner = Application.Current.MainWindow };
        window.Show();
        for (var i = 0; i < wizard.Steps.Count; i++)
        {
            await wizard.ShowStepForPreviewAsync(i);
            await Task.Delay(_renderPause);
            Save(window, System.IO.Path.Combine(folder, string.Format(System.Globalization.CultureInfo.InvariantCulture, fileNamePattern, i + 1)));
        }

        window.Close();
    }

    /// <summary>
    /// Renders the window's content on the theme background (Mica cannot be captured), with rounded corners
    /// and a soft shadow so the picture looks like a window on any README background.
    /// </summary>
    private static void Save(Window window, string path)
    {
        if (window.Content is not FrameworkElement content)
        {
            return;
        }

        var width = content.ActualWidth;
        var height = content.ActualHeight;
        var background = Application.Current.TryFindResource("ApplicationBackgroundBrush") as Brush ?? Brushes.White;
        var stroke = Application.Current.TryFindResource("ControlStrokeColorDefaultBrush") as Brush ?? Brushes.Gray;
        var frame = new System.Windows.Controls.Grid
        {
            Width = width,
            Height = height,
            Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 6, Direction = 270, Opacity = 0.3 },
        };
        frame.Children.Add(new Rectangle { RadiusX = CornerRadius, RadiusY = CornerRadius, Fill = background });
        frame.Children.Add(new Rectangle
        {
            RadiusX = CornerRadius,
            RadiusY = CornerRadius,
            Fill = new VisualBrush(content) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top },
            Stroke = stroke,
            StrokeThickness = 1,
        });
        var host = new System.Windows.Controls.Border { Padding = new Thickness(ShadowMargin), Child = frame };
        var size = new Size(width + (2 * ShadowMargin), height + (2 * ShadowMargin));
        host.Measure(size);
        host.Arrange(new Rect(size));
        host.UpdateLayout();

        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(size.Width * Scale), (int)Math.Ceiling(size.Height * Scale), 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
        bitmap.Render(host);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
#endif
