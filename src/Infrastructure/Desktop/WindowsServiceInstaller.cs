using System.Diagnostics;
using System.ServiceProcess;
using Otools.Net.StartAsAdmin.Core;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Installs the service with sc.exe after copying the binaries to Program Files.</summary>
public sealed class WindowsServiceInstaller(IInstallPayload payload) : IServiceInstaller
{
    private static readonly TimeSpan _statusTimeout = TimeSpan.FromSeconds(30);

    public string InstallFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), ServiceIdentity.VendorFolderName, "StartAsAdmin");

    private string InstalledServiceExecutable =>
        Path.Combine(InstallFolder, ServiceIdentity.BinariesFolderName, ServiceIdentity.ExecutableName);

    public ServiceState GetState()
    {
        using var controller = FindController();
        if (controller is null)
        {
            return ServiceState.NotInstalled;
        }

        return controller.Status switch
        {
            ServiceControllerStatus.Running => ServiceState.Running,
            ServiceControllerStatus.Stopped => ServiceState.Stopped,
            ServiceControllerStatus.StartPending or ServiceControllerStatus.ContinuePending => ServiceState.Starting,
            ServiceControllerStatus.StopPending or ServiceControllerStatus.PausePending => ServiceState.Stopping,
            _ => ServiceState.Unknown,
        };
    }

    public async Task InstallAsync(CancellationToken cancellationToken)
    {
        var wasInstalled = GetState() != ServiceState.NotInstalled;
        if (wasInstalled)
        {
            await StopAsync(cancellationToken).ConfigureAwait(false);
        }

        payload.DeployTo(InstallFolder);
        var registration = wasInstalled
            ? ServiceControlCommands.UpdatePath(InstalledServiceExecutable)
            : ServiceControlCommands.Create(InstalledServiceExecutable);
        await RunServiceControlAsync(registration, cancellationToken).ConfigureAwait(false);
        await RunServiceControlAsync(ServiceControlCommands.SetDescription(), cancellationToken).ConfigureAwait(false);
        await RunServiceControlAsync(ServiceControlCommands.SetRecovery(), cancellationToken).ConfigureAwait(false);
        StartMenuShortcut.Create(Path.Combine(InstallFolder, ServiceIdentity.AppExecutableName));
        await StartAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes the service and everything <see cref="InstallAsync"/> created. Safe to run again: steps
    /// whose target is already gone are skipped.
    /// </summary>
    public async Task<InstallFolderRemoval> UninstallAsync(CancellationToken cancellationToken)
    {
        if (GetState() != ServiceState.NotInstalled)
        {
            await StopAsync(cancellationToken).ConfigureAwait(false);
            await RunServiceControlAsync(ServiceControlCommands.Delete(), cancellationToken).ConfigureAwait(false);
        }

        StartMenuShortcut.Delete();
        DeleteEventLogSource();
        return await InstallFolderRemover.RemoveAsync(InstallFolder, AppContext.BaseDirectory, cancellationToken).ConfigureAwait(false);
    }

    public Task StartAsync(CancellationToken cancellationToken) =>
        Task.Run(() => ChangeStatus(c => c.Start(), ServiceControllerStatus.Running), cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) =>
        Task.Run(() => ChangeStatus(c => c.Stop(), ServiceControllerStatus.Stopped), cancellationToken);

    private static void ChangeStatus(Action<ServiceController> change, ServiceControllerStatus target)
    {
        using var controller = FindController() ?? throw new InvalidOperationException("The service is not installed.");
        if (controller.Status != target)
        {
            change(controller);
            controller.WaitForStatus(target, _statusTimeout);
        }
    }

    private static ServiceController? FindController() =>
        ServiceController.GetServices().FirstOrDefault(s => s.ServiceName == ServiceIdentity.ServiceName);

    /// <summary>The service's event-log source is registered on its first log entry (Application log).</summary>
    private static void DeleteEventLogSource()
    {
        if (EventLog.SourceExists(ServiceIdentity.ServiceName))
        {
            EventLog.DeleteEventSource(ServiceIdentity.ServiceName);
        }
    }

    private static async Task RunServiceControlAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start sc.exe.");
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(ServiceControlCommands.DescribeFailure(arguments[0], process.ExitCode, output));
        }
    }
}
