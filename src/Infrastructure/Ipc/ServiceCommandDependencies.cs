using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Infrastructure.Orchestration;

namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>Services used by <see cref="ServiceCommandHandler"/> (grouped to keep its constructor readable).</summary>
public sealed record ServiceCommandDependencies(
    IManagedTaskRepository Tasks,
    ICredentialVault Vault,
    ICredentialVerifier Verifier,
    IScheduledTaskRegistrar Registrar,
    TaskLaunchCoordinator Coordinator,
    ILaunchHistoryStore History,
    IBootPerformanceReader BootReader,
    IExecutableTrustChecker TrustChecker);
