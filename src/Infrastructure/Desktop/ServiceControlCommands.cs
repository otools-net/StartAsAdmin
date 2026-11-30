using Otools.Net.StartAsAdmin.Core;

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Arguments for <c>sc.exe</c>. Kept separate so the exact command lines are unit-tested.</summary>
public static class ServiceControlCommands
{
    /// <summary>Restart after 5 s, 5 s, then 30 s; reset the failure count after a day.</summary>
    public const string FailureActions = "restart/5000/restart/5000/restart/30000";

    private const string ResetSeconds = "86400";

    public static IReadOnlyList<string> Create(string serviceExecutablePath) =>
    [
        "create", ServiceIdentity.ServiceName,
        "binPath=", Quote(serviceExecutablePath),
        "start=", "auto",
        "obj=", "LocalSystem",
        "DisplayName=", ServiceIdentity.DisplayName,
    ];

    public static IReadOnlyList<string> UpdatePath(string serviceExecutablePath) =>
        ["config", ServiceIdentity.ServiceName, "binPath=", Quote(serviceExecutablePath), "start=", "auto"];

    public static IReadOnlyList<string> SetDescription() =>
        ["description", ServiceIdentity.ServiceName, ServiceIdentity.Description];

    public static IReadOnlyList<string> SetRecovery() =>
        ["failure", ServiceIdentity.ServiceName, "reset=", ResetSeconds, "actions=", FailureActions];

    public static IReadOnlyList<string> Delete() => ["delete", ServiceIdentity.ServiceName];

    /// <summary>The service path must be quoted, otherwise "C:\Program Files\..." is an unquoted-path vulnerability.</summary>
    private static string Quote(string path) => $"\"{path}\"";
}
