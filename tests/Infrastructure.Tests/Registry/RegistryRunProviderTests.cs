using Microsoft.Extensions.Time.Testing;
using Microsoft.Win32;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Registry;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Registry;

public sealed class RegistryRunProviderTests : IDisposable
{
    private readonly TemporaryRegistryKey _root = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero));
    private readonly RunKeyLocation _run;
    private readonly RunKeyLocation _runOnce;
    private readonly RegistryRunProvider _provider;

    public RegistryRunProviderTests()
    {
        _run = new RunKeyLocation(RegistryHive.CurrentUser, _root.Child("Run"), _root.Child(@"Approved\Run"), StartupScope.CurrentUser, false);
        _runOnce = new RunKeyLocation(RegistryHive.CurrentUser, _root.Child("RunOnce"), null, StartupScope.CurrentUser, false);
        _provider = new RegistryRunProvider([_run, _runOnce], _time);
    }

    public void Dispose() => _root.Dispose();

    [Fact]
    public void GetEntries_ReadsValuesFromEveryLocation()
    {
        SetRunValue("Run", "CoreTemp", "\"C:\\ct.exe\" /min");
        SetRunValue("RunOnce", "Setup", "C:\\setup.exe");

        var entries = _provider.GetEntries();

        Assert.Equal(2, entries.Count);
        var coreTemp = Assert.Single(entries, e => e.Name == "CoreTemp");
        Assert.Equal("\"C:\\ct.exe\" /min", coreTemp.Command);
        Assert.Equal(StartupSourceKind.Registry, coreTemp.Source);
        Assert.True(coreTemp.IsEnabled);
        Assert.True(coreTemp.CanDisable);
        Assert.False(Assert.Single(entries, e => e.Name == "Setup").CanDisable);
    }

    [Fact]
    public void GetEntries_KeepsEnvironmentVariablesUnexpanded()
    {
        using (var key = _root.Open("Run", writable: true))
        {
            key.SetValue("App", "%ProgramFiles%\\app.exe", RegistryValueKind.ExpandString);
        }

        Assert.Equal("%ProgramFiles%\\app.exe", Assert.Single(_provider.GetEntries()).Command);
    }

    [Fact]
    public void GetEntries_MissingKey_ReturnsEmpty() => Assert.Empty(_provider.GetEntries());

    [Fact]
    public void SetEnabled_False_WritesDisabledApprovedValue()
    {
        SetRunValue("Run", "CoreTemp", "C:\\ct.exe");
        var entry = Assert.Single(_provider.GetEntries());

        _provider.SetEnabled(entry, false);

        Assert.False(Assert.Single(_provider.GetEntries()).IsEnabled);
        using var approved = _root.Open(@"Approved\Run");
        var value = StartupApprovedValue.Parse((byte[])approved.GetValue("CoreTemp")!);
        Assert.Equal(_time.GetUtcNow().UtcDateTime, value.DisabledAtUtc);
    }

    [Fact]
    public void SetEnabled_True_ReEnables()
    {
        SetRunValue("Run", "CoreTemp", "C:\\ct.exe");
        var entry = Assert.Single(_provider.GetEntries());
        _provider.SetEnabled(entry, false);

        _provider.SetEnabled(entry, true);

        Assert.True(Assert.Single(_provider.GetEntries()).IsEnabled);
    }

    [Fact]
    public void SetEnabled_RunOnce_Throws()
    {
        SetRunValue("RunOnce", "Setup", "C:\\setup.exe");
        var entry = Assert.Single(_provider.GetEntries());

        Assert.Throws<InvalidOperationException>(() => _provider.SetEnabled(entry, false));
    }

    [Fact]
    public void Delete_RemovesValueAndApprovedState()
    {
        SetRunValue("Run", "CoreTemp", "C:\\ct.exe");
        var entry = Assert.Single(_provider.GetEntries());
        _provider.SetEnabled(entry, false);

        _provider.Delete(entry);

        Assert.Empty(_provider.GetEntries());
        using var approved = _root.Open(@"Approved\Run");
        Assert.Null(approved.GetValue("CoreTemp"));
    }

    [Fact]
    public void Delete_UnknownLocation_Throws()
    {
        var foreign = new StartupEntry
        {
            Id = "x",
            Name = "x",
            Command = "x",
            Source = StartupSourceKind.Registry,
            Scope = StartupScope.CurrentUser,
            Location = @"HKCU\Nowhere",
        };

        Assert.Throws<InvalidOperationException>(() => _provider.Delete(foreign));
    }

    [Fact]
    public void StandardLocations_CoverUserAndMachineKeys()
    {
        var user = RunKeyLocations.ForUser("S-1-5-21-1");
        var machine = RunKeyLocations.ForMachine();

        Assert.All(user, l => Assert.StartsWith("S-1-5-21-1\\", l.KeyPath, StringComparison.Ordinal));
        Assert.Contains(machine, l => l.Is32Bit && l.ApprovedKeyPath!.EndsWith("Run32", StringComparison.Ordinal));
        Assert.Equal(2, machine.Count(l => l.ApprovedKeyPath is null));
    }

    private void SetRunValue(string keyName, string valueName, string command)
    {
        using var key = _root.Open(keyName, writable: true);
        key.SetValue(valueName, command);
    }
}
