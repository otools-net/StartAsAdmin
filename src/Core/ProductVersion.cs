using System.Reflection;

namespace Otools.Net.StartAsAdmin.Core;

/// <summary>
/// The SemVer version of the product (e.g. <c>1.2.0</c> or <c>1.3.0-alpha.0.4</c>), taken from the git tag at
/// build time (MinVer). Use this instead of <c>AssemblyName.Version</c>, which only carries the major version.
/// </summary>
public static class ProductVersion
{
    /// <summary>The version of the given assembly, without build metadata (the part after '+').</summary>
    public static string Of(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return string.IsNullOrWhiteSpace(informational)
            ? assembly.GetName().Version?.ToString(3) ?? "0.0.0"
            : WithoutMetadata(informational);
    }

    /// <summary>Removes SemVer build metadata: <c>1.2.0+abc123</c> becomes <c>1.2.0</c>.</summary>
    public static string WithoutMetadata(string version)
    {
        ArgumentNullException.ThrowIfNull(version);
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? version : version[..plus];
    }
}
