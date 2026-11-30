using Win32Registry = Microsoft.Win32.Registry;
using Microsoft.Win32;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

/// <summary>A unique key under HKCU\Software\Otools.Tests, deleted on dispose.</summary>
internal sealed class TemporaryRegistryKey : IDisposable
{
    private const string Root = @"Software\Otools.Tests";

    public TemporaryRegistryKey()
    {
        Path = $@"{Root}\{Guid.NewGuid():N}";
        using var key = Win32Registry.CurrentUser.CreateSubKey(Path);
    }

    /// <summary>Path below HKCU.</summary>
    public string Path { get; }

    public string Child(string name) => $@"{Path}\{name}";

    public RegistryKey Open(string childPath, bool writable = false) =>
        Win32Registry.CurrentUser.CreateSubKey(Child(childPath), writable);

    public void Dispose() => Win32Registry.CurrentUser.DeleteSubKeyTree(Path, throwOnMissingSubKey: false);
}
