namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Result of checking whether a non-administrator could replace an executable.</summary>
/// <param name="IsTrusted">True when only administrators/SYSTEM can modify the file and its folder.</param>
/// <param name="Issues">Human-readable reasons why the location is not trusted.</param>
public sealed record ExecutableTrustReport(bool IsTrusted, IReadOnlyList<string> Issues);
