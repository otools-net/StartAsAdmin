using System.Security.Principal;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Views;
using Otools.Net.StartAsAdmin.Infrastructure.Security;

namespace Otools.Net.StartAsAdmin.App;

/// <summary>Application entry: builds the DI host, applies the theme and opens the main window.</summary>
public partial class App
{
    private IHost? _host;

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        TraceBindingErrorsInDebugBuilds();
        Views.Behaviors.MouseWheelScrollRouter.Register();
        var session = CreateSession(AppArguments.Parse(e.Args));
        var builder = Host.CreateApplicationBuilder();
#if DEBUG
        var screenshotFolder = Diagnostics.ScreenshotRunner.GetOutputFolder(e.Args);
        if (screenshotFolder is not null)
        {
            // Sample data only: an administrator-mode session with a generic account name.
            session = session with { ProcessAccountName = @"PC\Admin", IsElevated = true, StartAction = StartAction.None };
        }
#endif
        builder.Services.AddStartAsAdminApp(session);
#if DEBUG
        if (screenshotFolder is not null)
        {
            Diagnostics.DemoData.AddDemoData(builder.Services, TimeProvider.System);
        }
#endif
        _host = builder.Build();
        await _host.StartAsync();

        var services = _host.Services;
        var mainWindow = services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
        services.GetRequiredService<IAppThemeService>().Apply(services.GetRequiredService<ISettingsService>().Current.Theme);

#if DEBUG
        if (Diagnostics.SmokeTestRunner.IsRequested(e.Args))
        {
            await Diagnostics.SmokeTestRunner.RunAsync(services, mainWindow);
            return;
        }

        if (screenshotFolder is not null)
        {
            await Diagnostics.ScreenshotRunner.RunAsync(services, mainWindow, screenshotFolder);
            return;
        }
#endif

        if (session.StartAction == StartAction.FirstRunWizard || !services.GetRequiredService<ISettingsService>().Current.FirstRunCompleted)
        {
            mainWindow.OpenFirstRunWizard(resumeAfterElevation: session.StartAction == StartAction.FirstRunWizard);
        }
    }

    private async void OnExit(object sender, ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(2));
            _host.Dispose();
        }
    }

    /// <summary><c>%LOCALAPPDATA%\Otools\StartAsAdmin\logs\app-errors.log</c>; mentioned in the troubleshooting guide.</summary>
    public static string ErrorLogPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Otools", "StartAsAdmin", "logs", "app-errors.log");

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Last-resort guard: log and show the problem instead of closing the window without a word.
        WriteErrorLog(e.Exception);
        System.Windows.MessageBox.Show(e.Exception.Message, "StartAsAdmin – unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    /// <summary>
    /// Debug builds write WPF binding errors to <c>logs\binding-errors.log</c> next to the error log, so
    /// broken XAML bindings can be found without watching the debugger output (see agents/findings.md).
    /// </summary>
    [System.Diagnostics.Conditional("DEBUG")]
    private static void TraceBindingErrorsInDebugBuilds()
    {
        var bindingLog = Path.Combine(Path.GetDirectoryName(ErrorLogPath)!, "binding-errors.log");
        Directory.CreateDirectory(Path.GetDirectoryName(bindingLog)!);
        System.Diagnostics.PresentationTraceSources.Refresh();
        System.Diagnostics.PresentationTraceSources.DataBindingSource.Switch.Level = System.Diagnostics.SourceLevels.Error;
        System.Diagnostics.PresentationTraceSources.DataBindingSource.Listeners.Add(
            new System.Diagnostics.TextWriterTraceListener(bindingLog) { TraceOutputOptions = System.Diagnostics.TraceOptions.DateTime });
        System.Diagnostics.Trace.AutoFlush = true;
    }

    /// <summary>Writes a handled problem to the error log (the user is not interrupted).</summary>
    internal static void LogError(string context, Exception exception) =>
        WriteErrorLog(new InvalidOperationException(context, exception));

    private static void WriteErrorLog(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ErrorLogPath)!);
            File.AppendAllText(ErrorLogPath, $"[{DateTimeOffset.Now:O}] {exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Logging must never crash the app.
        }
    }

    private static AppSession CreateSession(AppArguments arguments)
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new AppSession(
            arguments.InteractiveUserSid ?? CurrentProcessSecurity.CurrentUserSid(),
            identity.Name,
            CurrentProcessSecurity.IsElevatedAdministrator(),
            arguments.StartAction,
            RiskyEnvironment.Find(Environment.GetEnvironmentVariables()));
    }
}
