using System.Windows;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;
using Otools.Net.StartAsAdmin.App.Views.Wizards;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Creates wizard view models and shows them in a modal <see cref="WizardWindow"/>.</summary>
public sealed class WizardService(
    IStartAsAdminService service,
    IStartupCatalog catalog,
    IShellService shell,
    IElevationService elevation,
    IServiceInstaller installer,
    ISettingsService settings,
    INotificationService notifications,
    DashboardViewModel dashboard,
    AppSession session) : IWizardService
{
    public bool ShowFirstRun(bool resumeAfterElevation = false)
    {
        var wizard = new FirstRunWizardViewModel(elevation, installer, service, catalog, settings, session);
        var completed = ShowDialog(wizard, resumeAfterElevation ? wizard.ResumeAfterElevationAsync : wizard.StartAsync);

        // The dashboard page is reused and loaded before the wizard ran (service missing, no tasks yet); even a
        // cancelled wizard may have installed the service, so reload it either way.
        _ = dashboard.LoadCommand.ExecuteAsync(null);
        if (completed && wizard.ImportedCount > 0)
        {
            notifications.ShowSuccess(Strings.FirstRun_CompleteTitle, PluralText.Format(Strings.FirstRun_CompleteMessage, wizard.ImportedCount));
        }

        return completed;
    }

    public ManagedTask? ShowTaskEditor(ManagedTask? existing, StartupEntry? sourceEntry)
    {
        var defaultAccount = settings.Current.DefaultAdminAccount ?? (session.IsElevated ? session.ProcessAccountName : null);
        defaultAccount = defaultAccount is null ? null : Core.Parsing.AccountName.Shorten(defaultAccount);
        var wizard = TaskWizardViewModel.Create(service, catalog, shell, existing, sourceEntry, defaultAccount);
        if (!ShowDialog(wizard, wizard.StartAsync))
        {
            return null;
        }

        ReportTestRun(wizard.TestRunResult);
        return wizard.Result;
    }

    private void ReportTestRun(LaunchRecord? record)
    {
        if (record is null)
        {
            return;
        }

        if (record.Succeeded)
        {
            notifications.ShowSuccess(Strings.TaskWizard_TestRunStarted, UiText.Format(Strings.TaskWizard_TestRunReady, DurationFormatter.Format(record.StartDuration)));
        }
        else
        {
            notifications.ShowError(Strings.TaskWizard_TestRunFailed, record.ErrorMessage ?? Strings.Common_UnknownError);
        }
    }

    private static bool ShowDialog(WizardViewModel wizard, Func<Task> start)
    {
        var window = new WizardWindow(wizard, start) { Owner = Application.Current.MainWindow };
        return window.ShowDialog() == true;
    }
}
