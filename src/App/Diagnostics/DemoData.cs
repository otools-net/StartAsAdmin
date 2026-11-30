#if DEBUG
using Microsoft.Extensions.DependencyInjection;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Startup;

namespace Otools.Net.StartAsAdmin.App.Diagnostics;

/// <summary>
/// Debug-only sample data for README screenshots: replaces every service that would read this machine
/// (the StartAsAdmin service, startup entries, service state, user settings) with fixed, generic data, so
/// no real account, machine or program name ends up in a published picture.
/// </summary>
internal static class DemoData
{
    public const string AdminAccount = @".\Admin";
    private static readonly string _programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

    public static IServiceCollection AddDemoData(this IServiceCollection services, TimeProvider time)
    {
        var now = time.GetLocalNow();
        services.AddSingleton<IStartAsAdminService>(new DemoStartAsAdminService(now));
        services.AddSingleton<IStartupCatalog>(new DemoStartupCatalog());
        services.AddSingleton<IServiceInstaller>(new DemoServiceInstaller());
        services.AddSingleton<ISettingsService>(new DemoSettingsService());
        return services;
    }

    public static StartupEntry HardwareMonitorEntry { get; } = Entry(
        "Hardware Monitor", $@"""{_programFiles}\Hardware Monitor\Monitor.exe"" /min", StartupSourceKind.Registry,
        StartupScope.CurrentUser, @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", isEnabled: false);

    public static IReadOnlyList<ManagedTask> Tasks { get; } =
    [
        Task("Hardware Monitor", $@"{_programFiles}\Hardware Monitor\Monitor.exe", "/min", 0, 0) with { ImportedFrom = HardwareMonitorEntry },
        Task("Fan Control", $@"{_programFiles}\Fan Control\FanControl.exe", string.Empty, 5, 1),
        Task("RGB Lighting", $@"{_programFiles}\RGB Lighting\Lighting.exe", "--tray", 10, 2),
        Task("Disk Health", $@"{_programFiles}\Disk Health\DiskHealth.exe", string.Empty, 20, 3),
        Task("Backup Agent", $@"{_programFiles}\Backup Agent\agent.exe", "--background", 30, 4) with { LaunchMode = LaunchMode.TaskScheduler },
    ];

    private static ManagedTask Task(string name, string path, string arguments, int delaySeconds, int order) => new()
    {
        Id = new Guid($"00000000-0000-0000-0000-00000000000{order + 1}"),
        Name = name,
        ExecutablePath = path,
        Arguments = arguments,
        Delay = TimeSpan.FromSeconds(delaySeconds),
        AccountName = AdminAccount,
        Order = order,
    };

    private static StartupEntry Entry(string name, string command, StartupSourceKind source, StartupScope scope, string location, bool isEnabled = true) => new()
    {
        Id = $"{source}:{scope}:{name}",
        Name = name,
        Command = command,
        Source = source,
        Scope = scope,
        Location = location,
        IsEnabled = isEnabled,
    };

    private sealed class DemoStartAsAdminService(DateTimeOffset now) : IStartAsAdminService
    {
        private readonly List<ManagedTask> _tasks = [.. Tasks];

        public Task<ServiceStatusInfo> GetStatusAsync(CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult(new ServiceStatusInfo("1.0.0", now.AddHours(-3), _tasks.Count, @"C:\ProgramData\Otools\StartAsAdmin"));

        public Task<IReadOnlyList<ManagedTask>> GetTasksAsync(CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult<IReadOnlyList<ManagedTask>>(_tasks);

        public Task<ManagedTask> SaveTaskAsync(ManagedTask task, CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult(task);

        public Task DeleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;

        public Task<IReadOnlyList<string>> GetCredentialAccountsAsync(CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult<IReadOnlyList<string>>([AdminAccount]);

        public Task SetCredentialAsync(string accountName, string password, CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;

        public Task RemoveCredentialAsync(string accountName, CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;

        public Task<LaunchRecord> TestRunAsync(Guid taskId, CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult(Launches(now, 1)[0]);

        public Task<IReadOnlyList<LaunchRecord>> GetLaunchHistoryAsync(int maxCount, CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult<IReadOnlyList<LaunchRecord>>([.. Launches(now, 7).Take(maxCount)]);

        public Task<IReadOnlyList<BootRecord>> GetBootHistoryAsync(int maxCount, CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult<IReadOnlyList<BootRecord>>([.. Boots(now).Take(maxCount)]);

        public Task<ExecutableTrustReport> CheckExecutableAsync(string executablePath, CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult(new ExecutableTrustReport(true, []));

        /// <summary>Newest first: one record per task per logon, with slightly varying start-up times.</summary>
        private static List<LaunchRecord> Launches(DateTimeOffset now, int logons)
        {
            var records = new List<LaunchRecord>();
            for (var day = 0; day < logons; day++)
            {
                var logon = now.AddHours(-2).AddDays(-day);
                foreach (var task in Tasks)
                {
                    var started = logon + task.Delay + TimeSpan.FromMilliseconds(300);
                    var startup = TimeSpan.FromMilliseconds(700 + (((task.Order * 37) + (day * 53)) % 900));
                    var isService = task.LaunchMode == LaunchMode.Service;
                    records.Add(new LaunchRecord
                    {
                        Id = records.Count + 1,
                        TaskId = task.Id,
                        TaskName = task.Name,
                        LogonTime = logon,
                        ScheduledTime = logon + task.Delay,
                        StartedTime = started,
                        ReadyTime = isService ? started + startup : null,
                        Succeeded = true,
                    });
                }
            }

            return [.. records.OrderByDescending(r => r.StartedTime)];
        }

        private static IEnumerable<BootRecord> Boots(DateTimeOffset now)
        {
            int[] totals = [38, 41, 36, 44, 39, 35, 37, 33, 34, 32];
            for (var i = 0; i < totals.Length; i++)
            {
                var total = TimeSpan.FromSeconds(totals[i]);
                var mainPath = TimeSpan.FromSeconds(totals[i] * 0.55);
                yield return new BootRecord(now.AddHours(-2.1).AddDays(-i), total, mainPath, total - mainPath);
            }
        }
    }

    private sealed class DemoStartupCatalog : IStartupCatalog
    {
        private static readonly StartupCatalogResult _result = new(
        [
            HardwareMonitorEntry,
            Entry("Windows Security notification icon", @"%windir%\system32\SecurityHealthSystray.exe", StartupSourceKind.Registry,
                StartupScope.AllUsers, @"HKLM\Software\Microsoft\Windows\CurrentVersion\Run"),
            Entry("Cloud Drive", $@"""{_programFiles}\Cloud Drive\CloudDrive.exe"" /background", StartupSourceKind.Registry,
                StartupScope.CurrentUser, @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run"),
            Entry("Chat", $@"""%LOCALAPPDATA%\Chat\Chat.exe"" --minimized", StartupSourceKind.Registry,
                StartupScope.CurrentUser, @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", isEnabled: false),
            Entry("Notes.lnk", @"%APPDATA%\Notes\Notes.exe", StartupSourceKind.StartupFolder,
                StartupScope.CurrentUser, @"%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup"),
            Entry("Printer Assistant.lnk", $@"{_programFiles}\Printer\Assistant.exe", StartupSourceKind.StartupFolder,
                StartupScope.AllUsers, @"%ProgramData%\Microsoft\Windows\Start Menu\Programs\StartUp"),
            Entry("Updater Logon", $@"""{_programFiles}\Updater\update.exe"" /check", StartupSourceKind.ScheduledTask,
                StartupScope.AllUsers, @"\Updater Logon"),
        ], []);

        public Task<StartupCatalogResult> GetAllAsync() => System.Threading.Tasks.Task.FromResult(_result);

        public Task SetEnabledAsync(StartupEntry entry, bool enabled) => System.Threading.Tasks.Task.CompletedTask;

        public Task<string> DeleteAsync(StartupEntry entry) => System.Threading.Tasks.Task.FromResult(string.Empty);
    }

    private sealed class DemoServiceInstaller : IServiceInstaller
    {
        public string InstallFolder => $@"{_programFiles}\Otools\StartAsAdmin";

        public ServiceState GetState() => ServiceState.Running;

        public Task InstallAsync(CancellationToken cancellationToken) => System.Threading.Tasks.Task.CompletedTask;

        public Task<InstallFolderRemoval> UninstallAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException("Not available with sample data.");

        public Task StartAsync(CancellationToken cancellationToken) => System.Threading.Tasks.Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => System.Threading.Tasks.Task.CompletedTask;
    }

    /// <summary>In memory: screenshots must not change the user's real settings (theme, first-run state).</summary>
    private sealed class DemoSettingsService : ISettingsService
    {
        public AppSettings Current { get; private set; } = new() { FirstRunCompleted = true, DefaultAdminAccount = AdminAccount };

        public void Update(Func<AppSettings, AppSettings> change) => Current = change(Current);
    }
}
#endif
