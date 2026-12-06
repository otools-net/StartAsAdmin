using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.App.Views;
using Otools.Net.StartAsAdmin.App.Views.Pages;
using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Folders;
using Otools.Net.StartAsAdmin.Infrastructure.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;
using Wpf.Ui;
using Wpf.Ui.Abstractions;

namespace Otools.Net.StartAsAdmin.App;

/// <summary>Dependency-injection setup of the desktop app.</summary>
public static class AppComposition
{

    public static IServiceCollection AddStartAsAdminApp(this IServiceCollection services, AppSession session)
    {
        var profilePath = UserProfilePaths.GetProfilePath(session.InteractiveUserSid);
        services.AddSingleton(session);
        services.AddSingleton(TimeProvider.System);

        AddInfrastructure(services, session, profilePath);
        AddUiServices(services);
        AddViewsAndViewModels(services);
        return services;
    }

    private static void AddInfrastructure(IServiceCollection services, AppSession session, string profilePath)
    {
        services.AddSingleton<IPipeTransport>(_ => NamedPipeTransport.CreateDefault());
        services.AddSingleton<IStartAsAdminService, StartAsAdminServiceClient>();
        services.AddSingleton<IServiceInstaller>(_ => new WindowsServiceInstaller(PortablePackage.CreateInstallPayload()));
        services.AddSingleton<IUninstallCleanup>(_ => new UninstallCleanup(DataDirectory.Default));
        services.AddSingleton<IServiceUninstaller, ServiceUninstaller>();
        services.AddSingleton<ISettingsService>(_ => new SettingsService(new AppSettingsStore(AppSettingsStore.PathForProfile(profilePath))));
        services.AddSingleton(_ => new HelpLibrary(
            PortablePackage.ResolveHelpFolder(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ServiceIdentity.VendorFolderName, "StartAsAdmin", "Portable")),
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName));
        services.AddSingleton<IStartupCatalog>(provider =>
        {
            var time = provider.GetRequiredService<TimeProvider>();
            var backupFolder = Path.Combine(profilePath, "AppData", "Local", ServiceIdentity.VendorFolderName, "StartAsAdmin", "Backups");
            var catalog = new StartupEntryCatalog(
                StartupSources.CreateProviders(session.InteractiveUserSid, time),
                new StartupEntryBackup(backupFolder, time));
            return new StartupCatalogAdapter(catalog);
        });
    }

    private static void AddUiServices(IServiceCollection services)
    {
        services.AddSingleton<ISnackbarService, SnackbarService>();
        services.AddSingleton<INotificationService, SnackbarNotificationService>();
        services.AddSingleton<IDialogService, WpfUiDialogService>();
        services.AddSingleton<IElevationService, ElevationService>();
        services.AddSingleton<IShellService, ShellService>();
        services.AddSingleton<IAppThemeService, AppThemeService>();
        services.AddSingleton<IWizardService, WizardService>();
        services.AddSingleton<INavigationViewPageProvider, NavigationPageProvider>();
        services.AddSingleton<HelpNavigator>();
        services.AddSingleton<ITrayIcon, NotifyTrayIcon>();
        services.AddSingleton<TrayBehavior>();
    }

    private static void AddViewsAndViewModels(IServiceCollection services)
    {
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<DashboardPage>();
        services.AddSingleton<StartupEntriesViewModel>();
        services.AddSingleton<StartupEntriesPage>();
        services.AddSingleton<ManagedTasksViewModel>();
        services.AddSingleton<ManagedTasksPage>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<SettingsPage>();
        services.AddSingleton<HelpViewModel>();
        services.AddSingleton<HelpPage>();
    }
}
