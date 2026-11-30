using Microsoft.Win32;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

namespace Otools.Net.StartAsAdmin.Infrastructure.Registry;

/// <summary>Startup entries stored as values of Run/RunOnce registry keys.</summary>
public sealed class RegistryRunProvider(IReadOnlyList<RunKeyLocation> locations, TimeProvider timeProvider)
    : IStartupSourceProvider
{
    private const string IdPrefix = "reg";

    public StartupSourceKind Kind => StartupSourceKind.Registry;

    public IReadOnlyList<StartupEntry> GetEntries() => locations.SelectMany(ReadLocation).ToList();

    public void SetEnabled(StartupEntry entry, bool enabled)
    {
        var location = FindLocation(entry);
        if (location.ApprovedKeyPath is null)
        {
            throw new InvalidOperationException(UiText.Format(InfrastructureStrings.Entry_RunOnceCannotDisable, entry.Name));
        }

        using var baseKey = location.OpenBaseKey();
        StartupApprovedStore.SetEnabled(baseKey, location.ApprovedKeyPath, entry.Name, enabled, timeProvider.GetUtcNow().UtcDateTime);
    }

    public void Delete(StartupEntry entry)
    {
        var location = FindLocation(entry);
        using var baseKey = location.OpenBaseKey();
        using (var runKey = baseKey.OpenSubKey(location.KeyPath, writable: true))
        {
            runKey?.DeleteValue(entry.Name, throwOnMissingValue: false);
        }

        StartupApprovedStore.Remove(baseKey, location.ApprovedKeyPath, entry.Name);
    }

    private static IEnumerable<StartupEntry> ReadLocation(RunKeyLocation location)
    {
        using var baseKey = location.OpenBaseKey();
        using var runKey = TryOpen(baseKey, location.KeyPath);
        if (runKey is null)
        {
            return [];
        }

        return runKey.GetValueNames()
            .Where(name => !string.IsNullOrEmpty(name))
            .Select(name => CreateEntry(location, baseKey, runKey, name))
            .ToList();
    }

    private static StartupEntry CreateEntry(RunKeyLocation location, RegistryKey baseKey, RegistryKey runKey, string valueName) => new()
    {
        Id = $"{IdPrefix}|{location.DisplayPath}|{valueName}",
        Name = valueName,
        Command = runKey.GetValue(valueName, string.Empty, RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString() ?? string.Empty,
        Source = StartupSourceKind.Registry,
        Scope = location.Scope,
        Location = location.DisplayPath,
        IsEnabled = StartupApprovedStore.IsEnabled(baseKey, location.ApprovedKeyPath, valueName),
        CanDisable = location.ApprovedKeyPath is not null,
        Is32Bit = location.Is32Bit,
    };

    private static RegistryKey? TryOpen(RegistryKey baseKey, string path)
    {
        try
        {
            return baseKey.OpenSubKey(path);
        }
        catch (System.Security.SecurityException)
        {
            return null;
        }
    }

    private RunKeyLocation FindLocation(StartupEntry entry) =>
        locations.FirstOrDefault(l => string.Equals(l.DisplayPath, entry.Location, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"Unknown registry location '{entry.Location}'.");
}
