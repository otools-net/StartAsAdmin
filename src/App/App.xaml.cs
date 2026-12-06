using System.Globalization;
using System.Security.Principal;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.Views;
using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Core.Notifications;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Folders;
using Otools.Net.StartAsAdmin.Infrastructure.Security;

namespace Otools.Net.StartAsAdmin.App;

/// <summary>Application entry: builds the DI host, applies the theme and opens the main window.</summary>
public partial class App
{
    private IHost? _host;

    /// <summary>The signal that later starts of the app use to bring this window forward (null when not owned).</summary>
    private IAppInstanceListener? _instanceListener;

    /// <summary>
    /// Chooses the UI language here, at the root of the UI thread, before any window exists. Set inside the async
    /// Startup handler it would only apply to that handler's own async flow: bindings, converters and commands
    /// run later outside it and would fall back to the thread's original language (see agents/findings.md).
    /// </summary>
    public App() => AppLanguage.Apply(ResolveLanguage(Environment.GetCommandLineArgs()[1..]));

    private static CultureInfo ResolveLanguage(IReadOnlyList<string> args)
    {
        var arguments = AppArguments.Parse(args);
        var saved = ReadSavedLanguage(arguments);
#if DEBUG
        // Smoke test and screenshots: "--language" wins over the saved choice, so every language can be checked.
        if (Diagnostics.SmokeTestRunner.IsRequested(args) || Diagnostics.ScreenshotRunner.GetOutputFolder(args) is not null)
        {
            saved = null;
        }
#endif
        return AppLanguage.Resolve(saved, arguments.Language, CultureInfo.CurrentUICulture);
    }

    /// <summary>The language saved in the interactive user's settings (the same file the settings service reads later).</summary>
    /// <remarks>Not worth failing the start for: without it the app opens in the Windows display language.</remarks>
    private static string? ReadSavedLanguage(AppArguments arguments) => ReadSavedSettings(arguments)?.Language;

    /// <summary>The interactive user's settings, or null when they cannot be read (the problem is logged).</summary>
    private static AppSettings? ReadSavedSettings(AppArguments arguments)
    {
        try
        {
            var sid = arguments.InteractiveUserSid ?? CurrentProcessSecurity.CurrentUserSid();
            return new AppSettingsStore(AppSettingsStore.PathForProfile(UserProfilePaths.GetProfilePath(sid))).Load();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or InvalidOperationException)
        {
            LogError("Could not read the saved settings", ex);
            return null;
        }
    }

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        if (LogonNotification.Parse(e.Args) is { } notification)
        {
            await ShowLogonNotificationAsync(notification, AppArguments.Parse(e.Args));
            return;
        }

        TraceBindingErrorsInDebugBuilds();
        Views.Behaviors.MouseWheelScrollRouter.Register();
        var arguments = AppArguments.Parse(e.Args);
        var session = CreateSession(arguments);
        if (!IsDiagnosticRun(e.Args) && !await ClaimSingleInstanceAsync(arguments, session))
        {
            AppLifetime.Shutdown();
            return;
        }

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
        _instanceListener?.Listen(() => mainWindow.Dispatcher.BeginInvoke(mainWindow.BringToFront));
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

        if (session.StartAction is StartAction.FirstRunWizard or StartAction.FirstRunWizardWelcome
            || !services.GetRequiredService<ISettingsService>().Current.FirstRunCompleted)
        {
            mainWindow.OpenFirstRunWizard(resumeAfterElevation: session.StartAction == StartAction.FirstRunWizard);
        }
    }

    /// <summary>
    /// One window per session: when another copy runs, it is asked to show its window and this copy exits. Returns
    /// false when this copy must exit.
    /// </summary>
    private async Task<bool> ClaimSingleInstanceAsync(AppArguments arguments, AppSession session)
    {
        var channel = new AppInstanceChannel(AppInstanceChannel.DefaultName, new SecurityIdentifier(session.InteractiveUserSid));
        // The restart arguments always carry the signed-in user's SID; a normal start has none.
        var claim = await SingleInstanceGate.ClaimAsync(
            channel, arguments.InteractiveUserSid is not null, session.IsElevated, SingleInstanceGate.RestartWait, SingleInstanceGate.PollInterval);
        switch (claim.Decision)
        {
            case InstanceDecision.Run:
                _instanceListener = claim.Listener;
                return true;
            case InstanceDecision.OtherCopyUnreachable:
                System.Windows.MessageBox.Show(Strings.App_AlreadyRunningMessage, Strings.App_AlreadyRunningTitle, MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            default:
                return false;
        }
    }

    /// <summary>Debug smoke test and screenshots run beside a normal copy and must neither wait for it nor bring it forward.</summary>
    private static bool IsDiagnosticRun(IReadOnlyList<string> args)
    {
#if DEBUG
        return Diagnostics.SmokeTestRunner.IsRequested(args) || Diagnostics.ScreenshotRunner.GetOutputFolder(args) is not null;
#else
        _ = args;
        return false;
#endif
    }

    /// <summary>Started by the service at logon: shows one notification without any window, then exits.</summary>
    private async Task ShowLogonNotificationAsync(LogonNotification notification, AppArguments arguments)
    {
        try
        {
            await LogonNotificationMode.RunAsync(notification, ReadSavedSettings(arguments) ?? new AppSettings());
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException or ArgumentException)
        {
            // Nobody is watching this process: log instead of showing an error dialog.
            LogError("Could not show the logon notification", ex);
        }
        finally
        {
            Shutdown();
        }
    }

    /// <summary>Windows signs out or shuts down: the main window must close, not hide in the notification area.</summary>
    private void OnSessionEnding(object sender, SessionEndingCancelEventArgs e) => AppLifetime.MarkExiting();

    private async void OnExit(object sender, ExitEventArgs e)
    {
        _instanceListener?.Dispose();
        if (_host is not null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(2));
            _host.Dispose();
        }
    }

    /// <summary><c>%LOCALAPPDATA%\Otools.net\StartAsAdmin\logs\app-errors.log</c>; mentioned in the troubleshooting guide.</summary>
    public static string ErrorLogPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ServiceIdentity.VendorFolderName, "StartAsAdmin", "logs", "app-errors.log");

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Last-resort guard: log and show the problem instead of closing the window without a word.
        WriteErrorLog(e.Exception);
        System.Windows.MessageBox.Show(e.Exception.Message, Strings.App_UnexpectedError, MessageBoxButton.OK, MessageBoxImage.Error);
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
