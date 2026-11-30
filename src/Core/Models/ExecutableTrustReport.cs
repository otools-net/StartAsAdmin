namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Result of checking whether a standard user could change what a task runs.</summary>
/// <param name="IsTrusted">True when no <paramref name="Issues"/> were found; the service refuses to start an untrusted task unless allowed.</param>
/// <param name="Issues">Why a standard user could change what runs (the program, a script it is given, its working folder).</param>
/// <param name="Warnings">
/// Things the administrator should look at but that do not block the task, such as a script host
/// (cmd, PowerShell) whose inline commands cannot be checked. Null from an older service.
/// </param>
public sealed record ExecutableTrustReport(bool IsTrusted, IReadOnlyList<string> Issues, IReadOnlyList<string>? Warnings = null);
