using Microsoft.Extensions.Logging.EventLog;
using Microsoft.Win32.TaskScheduler;
using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Diagnostics;
using Otools.Net.StartAsAdmin.Infrastructure.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Scheduler;
using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Service;

/// <summary>Dependency-injection setup of the service.</summary>
internal static class ServiceComposition
{
    /// <summary>
    /// Optional configuration key to use another data folder. Honoured only outside the Windows service
    /// (console runs and tests): the real service always uses <see cref="DataDirectory.Default"/>, so no
    /// configuration source can ever point it at a folder a standard user controls.
    /// </summary>
    public const string DataDirectoryKey = "StartAsAdmin:DataDirectory";

    public static IServiceCollection AddStartAsAdminService(this IServiceCollection services, IConfiguration configuration, bool runningAsService)
    {
        var dataDirectory = ResolveDataDirectory(configuration, runningAsService);
        services.AddWindowsService(options => options.ServiceName = ServiceIdentity.ServiceName);
        services.Configure<EventLogSettings>(settings => settings.SourceName = ServiceIdentity.ServiceName);
        if (runningAsService)
        {
            services.AddSingleton<IHostLifetime, SessionAwareServiceLifetime>();
        }

        AddStorage(services, dataDirectory);
        AddLaunching(services);
        AddPipe(services, dataDirectory);
        services.AddHostedService<ServiceBootstrapper>();
        services.AddHostedService<PipeServerWorker>();
        return services;
    }

    /// <summary>Status must work even when the task list is refused (tampered): then it reports 0 tasks.</summary>
    private static int CountTasks(IManagedTaskRepository tasks)
    {
        try
        {
            return tasks.GetAll().Count;
        }
        catch (InvalidDataException)
        {
            return 0;
        }
    }

    internal static DataDirectory ResolveDataDirectory(IConfiguration configuration, bool runningAsService) =>
        !runningAsService && configuration[DataDirectoryKey] is { Length: > 0 } custom ? new DataDirectory(custom) : DataDirectory.Default;

    private static void AddStorage(IServiceCollection services, DataDirectory data)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(data);
        services.AddSingleton(new DataFolderGuard(data, DataFolderTrust.Default));
        services.AddSingleton<IManagedTaskRepository>(_ => new JsonManagedTaskRepository(data.TasksFile, new TaskListSeal(data.TaskSealFile)));
        services.AddSingleton<ILaunchHistoryStore>(_ => new SqliteLaunchHistoryStore(data.HistoryDatabase));
        services.AddSingleton<ICredentialVault>(_ => new DpapiCredentialVault(data.CredentialsFile));
    }

    private static void AddLaunching(IServiceCollection services)
    {
        services.AddSingleton(TaskService.Instance);
        services.AddSingleton<ICredentialVerifier, WindowsCredentialVerifier>();
        services.AddSingleton<IScheduledTaskRegistrar, ScheduledTaskRegistrar>();
        services.AddSingleton<IExecutableTrustChecker, ExecutableTrustChecker>();
        services.AddSingleton<IBootPerformanceReader, BootPerformanceReader>();
        services.AddSingleton<IDesktopAccessProvider>(_ => new SessionHelperDesktopAccess(
            Environment.ProcessPath ?? throw new InvalidOperationException("Cannot determine the service executable path.")));
        services.AddSingleton<ITaskLauncher, InteractiveProcessLauncher>();
        services.AddSingleton<ILogonNotifier>(provider => new SessionUserNotifier(
            SessionUserNotifier.AppPathFor(AppContext.BaseDirectory), provider.GetRequiredService<ILogger<SessionUserNotifier>>()));
        services.AddSingleton<TaskLaunchCoordinator>();
        services.AddSingleton<LogonOrchestrator>();
    }

    private static void AddPipe(IServiceCollection services, DataDirectory data)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var version = Core.ProductVersion.Of(typeof(ServiceComposition).Assembly);
        services.AddSingleton(provider => new ServiceCommandDependencies(
            provider.GetRequiredService<IManagedTaskRepository>(),
            provider.GetRequiredService<ICredentialVault>(),
            provider.GetRequiredService<ICredentialVerifier>(),
            provider.GetRequiredService<IScheduledTaskRegistrar>(),
            provider.GetRequiredService<TaskLaunchCoordinator>(),
            provider.GetRequiredService<ILaunchHistoryStore>(),
            provider.GetRequiredService<IBootPerformanceReader>(),
            provider.GetRequiredService<IExecutableTrustChecker>()));
        services.AddSingleton(provider => new ServiceCommandHandler(
            provider.GetRequiredService<ServiceCommandDependencies>(),
            () => new ServiceStatusInfo(
                version, startedAt, CountTasks(provider.GetRequiredService<IManagedTaskRepository>()), data.RootPath,
                data.FindQuarantinedTaskLists()),
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<ServiceCommandHandler>>()));
    }
}
