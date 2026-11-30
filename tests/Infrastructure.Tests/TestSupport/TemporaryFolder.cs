namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

/// <summary>A unique folder under %TEMP%, deleted on dispose.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    public TemporaryFolder() =>
        Path = Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Otools.Tests", Guid.NewGuid().ToString("N"))).FullName;

    public string Path { get; }

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public string CreateFile(string name, string contents = "")
    {
        var path = File(name);
        System.IO.File.WriteAllText(path, contents);
        return path;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // A file may still be locked (e.g. SQLite); the OS cleans %TEMP% eventually.
        }
    }
}
