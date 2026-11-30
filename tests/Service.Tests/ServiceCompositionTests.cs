using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Infrastructure.Ipc;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Service.Tests;

public sealed class ServiceCompositionTests : IDisposable
{
    private readonly string _dataFolder = Path.Combine(Path.GetTempPath(), "Otools.Tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dataFolder))
        {
            Directory.Delete(_dataFolder, recursive: true);
        }
    }

    [Fact]
    public void Container_ResolvesEverythingTheServiceNeeds()
    {
        using var provider = BuildProvider();

        Assert.NotNull(provider.GetRequiredService<ServiceCommandHandler>());
        Assert.NotNull(provider.GetRequiredService<LogonOrchestrator>());
        Assert.NotNull(provider.GetRequiredService<ITaskLauncher>());
        Assert.Equal(2, provider.GetServices<IHostedService>().Count(s => s is ServiceBootstrapper or PipeServerWorker));
    }

    [Fact]
    public void DataDirectory_CanBeOverriddenForDevelopment()
    {
        using var provider = BuildProvider();

        Assert.Equal(_dataFolder, provider.GetRequiredService<DataDirectory>().RootPath);
    }

    [Fact]
    public void DataDirectory_OverrideIsIgnoredWhenRunningAsAService()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [ServiceComposition.DataDirectoryKey] = _dataFolder })
            .Build();

        Assert.Same(DataDirectory.Default, ServiceComposition.ResolveDataDirectory(configuration, runningAsService: true));
        Assert.Equal(_dataFolder, ServiceComposition.ResolveDataDirectory(configuration, runningAsService: false).RootPath);
    }

    [Fact]
    public void EventLogSource_IsTheServiceName()
    {
        using var provider = BuildProvider();

        var settings = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.Extensions.Logging.EventLog.EventLogSettings>>();
        Assert.Equal(Core.ServiceIdentity.ServiceName, settings.Value.SourceName);
    }

    [Fact]
    public void ConsoleMode_DoesNotReplaceHostLifetime()
    {
        using var provider = BuildProvider();

        Assert.IsNotType<SessionAwareServiceLifetime>(provider.GetService<IHostLifetime>());
    }

    [Fact]
    public async Task Launcher_SeesCredentialsStoredThroughTheContainerVault()
    {
        using var provider = BuildProvider();
        var accountName = $@"{Environment.MachineName}\NoSuchUser{Guid.NewGuid():N}"[..40];
        provider.GetRequiredService<ICredentialVault>().Save(accountName, "not-the-password");
        var task = new Core.Models.ManagedTask
        {
            Name = "Probe",
            ExecutablePath = @"C:\Windows\System32\notepad.exe",
            RunAs = Core.Models.RunAsAccount.SpecificAccount,
            AccountName = accountName,
        };

        var record = await provider.GetRequiredService<ITaskLauncher>().LaunchAsync(
            task, new Core.Models.LaunchContext(1, DateTimeOffset.UtcNow, Core.Models.LaunchTrigger.TestRun), CancellationToken.None);

        // The logon itself fails (unknown user), but the password must have been found.
        Assert.False(record.Succeeded);
        Assert.DoesNotContain("No password is stored", record.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void HelperVerb_InvalidSid_ReturnsFailureExitCode() =>
        Assert.Equal(1, DesktopAccessHelper.Run("not-a-sid"));

    private ServiceProvider BuildProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [ServiceComposition.DataDirectoryKey] = _dataFolder })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        services.AddSingleton<IHostApplicationLifetime, TestApplicationLifetime>();
        services.AddStartAsAdminService(configuration, runningAsService: false);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
