using System.Text.Json.Serialization;

namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>An existing Windows startup item (registry value, Startup folder file or scheduled task).</summary>
public sealed record StartupEntry
{
    /// <summary>Stable identifier built from source, location and name.</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>The command line that Windows runs (for shortcuts: the resolved target and arguments).</summary>
    public required string Command { get; init; }

    public required StartupSourceKind Source { get; init; }

    public required StartupScope Scope { get; init; }

    /// <summary>Registry key path, folder path or task folder that contains the entry.</summary>
    public required string Location { get; init; }

    /// <summary>File behind the entry: the shortcut file or the task path. Null for registry values.</summary>
    public string? FilePath { get; init; }

    public bool IsEnabled { get; init; } = true;

    /// <summary>False for RunOnce values, which Windows cannot disable (only delete).</summary>
    public bool CanDisable { get; init; } = true;

    public bool Is32Bit { get; init; }

    /// <summary>True when changing the entry needs administrator rights.</summary>
    [JsonIgnore]
    public bool RequiresElevation => Scope == StartupScope.AllUsers || Source == StartupSourceKind.ScheduledTask;
}
