namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Installs and controls the Windows service. Every change needs an elevated app.</summary>
public interface IServiceInstaller
{
    /// <summary>Folder the app and service are copied to (admin-only write access).</summary>
    string InstallFolder { get; }

    ServiceState GetState();

    /// <summary>Copies the binaries to <see cref="InstallFolder"/>, registers the service (auto start) and starts it.</summary>
    Task InstallAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Stops and unregisters the service, then removes the Start menu shortcut, the event-log source and
    /// the <see cref="InstallFolder"/> copy. Task list, history and passwords (ProgramData) are kept.
    /// </summary>
    Task<InstallFolderRemoval> UninstallAsync(CancellationToken cancellationToken);

    Task StartAsync(CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}
