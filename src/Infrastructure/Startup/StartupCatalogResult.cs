using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Startup;

/// <summary>Entries found plus readable errors for sources that could not be read.</summary>
public sealed record StartupCatalogResult(IReadOnlyList<StartupEntry> Entries, IReadOnlyList<string> Errors);
