#if DEBUG
using System.Windows;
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
/// Debug-only: <c>StartAsAdmin.exe --smoke-test</c> renders every page and every wizard step, then exits.
/// Combined with logs\binding-errors.log this lets agents verify XAML without looking at the screen.
/// </summary>
internal static class SmokeTestRunner
{
    public const string Switch = "--smoke-test";
    private static readonly TimeSpan _renderPause = TimeSpan.FromMilliseconds(800);

    public static bool IsRequested(IReadOnlyList<string> args) => args.Contains(Switch, StringComparer.OrdinalIgnoreCase);

    public static async Task RunAsync(IServiceProvider services, MainWindow mainWindow)
    {
        foreach (var page in new[] { typeof(DashboardPage), typeof(ManagedTasksPage), typeof(StartupEntriesPage), typeof(SettingsPage), typeof(HelpPage) })
        {
            mainWindow.Navigate(page);
            await Task.Delay(_renderPause);
        }

        var session = services.GetRequiredService<AppSession>();
        var service = services.GetRequiredService<IStartAsAdminService>();
        var catalog = services.GetRequiredService<IStartupCatalog>();
        await RenderWizardAsync(TaskWizardViewModel.Create(service, catalog, services.GetRequiredService<IShellService>(), null, null, @".\Admin"));
        await RenderWizardAsync(new FirstRunWizardViewModel(
            services.GetRequiredService<IElevationService>(),
            services.GetRequiredService<IServiceInstaller>(),
            service,
            catalog,
            services.GetRequiredService<ISettingsService>(),
            session));

        Application.Current.Shutdown();
    }

    private static async Task RenderWizardAsync(WizardViewModel wizard)
    {
        var window = new WizardWindow(wizard, () => Task.CompletedTask) { Owner = Application.Current.MainWindow };
        window.Show();
        for (var i = 0; i < wizard.Steps.Count; i++)
        {
            wizard.CurrentIndex = i;
            await Task.Delay(_renderPause);
        }

        window.Close();
    }
}
#endif
