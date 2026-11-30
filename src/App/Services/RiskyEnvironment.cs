using System.Collections;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// Environment variables that make the .NET runtime load extra code. An elevated app started with "Run as
/// administrator" gets its environment from the user's profile (<c>HKCU\Environment</c>), which any program the
/// user runs can change. <c>StartupHookSupport=false</c> and the global-only apphost search already neutralise
/// startup hooks and <c>DOTNET_ROOT</c>; a CLR profiler cannot be blocked from inside the process (it loads before
/// any managed code), so the app can only detect it and tell the administrator. See ADR-005.
/// </summary>
public static class RiskyEnvironment
{
    private static readonly string[] _names =
    [
        "DOTNET_STARTUP_HOOKS",
        "DOTNET_ADDITIONAL_DEPS",
        "DOTNET_SHARED_STORE",
        "DOTNET_ROOT",
        "DOTNET_ROOT_X64",
        "DOTNET_ROOT(x86)",
        "DOTNET_BUNDLE_EXTRACT_BASE_DIR",
        "CORECLR_ENABLE_PROFILING",
        "CORECLR_PROFILER",
        "CORECLR_PROFILER_PATH",
        "CORECLR_PROFILER_PATH_64",
        "CORECLR_PROFILER_PATH_32",
        "COR_ENABLE_PROFILING",
        "COR_PROFILER",
        "COR_PROFILER_PATH",
    ];

    /// <summary>Names from <paramref name="variables"/> that are set to a non-empty value, sorted.</summary>
    public static IReadOnlyList<string> Find(IDictionary variables)
    {
        ArgumentNullException.ThrowIfNull(variables);
        var present = new List<string>();
        foreach (DictionaryEntry entry in variables)
        {
            if (entry.Key is string name
                && entry.Value is string { Length: > 0 }
                && _names.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                present.Add(name);
            }
        }

        present.Sort(StringComparer.OrdinalIgnoreCase);
        return present;
    }
}
