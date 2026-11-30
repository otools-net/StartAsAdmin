using System.Text.Json.Serialization;
using Otools.Net.StartAsAdmin.Core.Resources;

namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>A program that StartAsAdmin starts at logon.</summary>
public sealed record ManagedTask
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Name { get; init; }

    public required string ExecutablePath { get; init; }

    public string Arguments { get; init; } = string.Empty;

    /// <summary>Optional working directory; defaults to the executable's folder.</summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>Time to wait after logon before starting the program.</summary>
    public TimeSpan Delay { get; init; }

    public RunAsAccount RunAs { get; init; } = RunAsAccount.SpecificAccount;

    /// <summary>Account name such as <c>.\Admin</c> or <c>DOMAIN\user</c>; used with <see cref="RunAsAccount.SpecificAccount"/>.</summary>
    public string? AccountName { get; init; }

    public bool RunElevated { get; init; } = true;

    public LaunchMode LaunchMode { get; init; } = LaunchMode.Service;

    public bool IsEnabled { get; init; } = true;

    /// <summary>Tie-breaker when several tasks share the same delay (lower runs first).</summary>
    public int Order { get; init; }

    /// <summary>
    /// Lets the service start the program even if a standard user could replace the executable.
    /// Off by default because that would allow privilege escalation.
    /// </summary>
    public bool AllowUntrustedLocation { get; init; }

    /// <summary>
    /// Set by the service when <see cref="AllowUntrustedLocation"/> is on: hashes of the files the task runs at
    /// the moment the administrator saved it. A launch is refused if any of them changed. Values sent by the
    /// app are ignored.
    /// </summary>
    public IReadOnlyList<FilePin>? Pins { get; init; }

    /// <summary>Account that last saved the task (set by the service from the pipe caller).</summary>
    public string? LastChangedBy { get; init; }

    /// <summary>When the task was last saved (set by the service).</summary>
    public DateTimeOffset? LastChangedAt { get; init; }

    /// <summary>
    /// The Windows startup entry this task replaced and that StartAsAdmin turned off, or null.
    /// Uninstalling the service offers to turn it back on, so the program still starts afterwards.
    /// </summary>
    public StartupEntry? ImportedFrom { get; init; }

    /// <summary>Folder used as working directory when the program starts.</summary>
    [JsonIgnore]
    public string EffectiveWorkingDirectory =>
        string.IsNullOrWhiteSpace(WorkingDirectory)
            ? Path.GetDirectoryName(ExecutablePath) ?? Environment.SystemDirectory
            : WorkingDirectory;

    /// <summary>Full command line passed to the new process (quoted executable plus arguments).</summary>
    [JsonIgnore]
    public string CommandLine =>
        string.IsNullOrWhiteSpace(Arguments) ? $"\"{ExecutablePath}\"" : $"\"{ExecutablePath}\" {Arguments}";

    /// <summary>Human-readable account description for lists.</summary>
    [JsonIgnore]
    public string AccountDisplay => RunAs switch
    {
        RunAsAccount.CurrentUser => CoreStrings.Account_SignedInUser,
        RunAsAccount.LocalSystem => "SYSTEM",
        _ => string.IsNullOrWhiteSpace(AccountName) ? CoreStrings.Account_None : Parsing.AccountName.Shorten(AccountName),
    };
}
