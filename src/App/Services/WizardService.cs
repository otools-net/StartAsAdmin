using System.Windows;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards.TaskEditor;
using Otools.Net.StartAsAdmin.App.Views.Wizards;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.Ipc;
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
    AppSession session) : IWizardService
{
    public bool ShowFirstRun(bool resumeAfterElevation = false)
    {
        var wizard = new FirstRunWizardViewModel(elevation, installer, service, catalog, settings, session);
        var completed = ShowDialog(wizard, resumeAfterElevation ? wizard.ResumeAfterElevationAsync : wizard.StartAsync);
        if (completed && wizard.ImportedCount > 0)
        {
            notifications.ShowSuccess("Setup complete", $"{wizard.ImportedCount} program(s) now start through StartAsAdmin.");
        }

        return completed;
    }

    public ManagedTask? ShowTaskEditor(ManagedTask? existing, StartupEntry? sourceEntry)
    {
        var defaultAccount = settings.Current.DefaultAdminAccount ?? (session.IsElevated ? session.ProcessAccountName : null);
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
            notifications.ShowSuccess("Test run started", $"Ready after {DurationFormatter.Format(record.StartDuration)}, without a UAC prompt.");
        }
        else
        {
            notifications.ShowError("Test run failed", record.ErrorMessage ?? "Unknown error");
        }
    }

    private static bool ShowDialog(WizardViewModel wizard, Func<Task> start)
    {
        var window = new WizardWindow(wizard, start) { Owner = Application.Current.MainWindow };
        return window.ShowDialog() == true;
    }
}
