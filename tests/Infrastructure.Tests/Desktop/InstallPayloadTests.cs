using System.IO.Compression;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Desktop;

public sealed class InstallPayloadTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Zip_DeployTo_ExtractsLayoutAndDeletesStaleFiles()
    {
        var zip = CreateZip(("StartAsAdmin.exe", "app"), ("service/svc.exe", "svc"), ("Help/01-start.md", "# Start"));
        var target = Directory.CreateDirectory(_folder.File("target")).FullName;
        Directory.CreateDirectory(Path.Combine(target, "old"));
        File.WriteAllText(Path.Combine(target, "old", "stale.dll"), "old");
        File.WriteAllText(Path.Combine(target, "StartAsAdmin.exe"), "previous version");

        new ZipInstallPayload(() => new MemoryStream(zip)).DeployTo(target);

        Assert.Equal("app", File.ReadAllText(Path.Combine(target, "StartAsAdmin.exe")));
        Assert.Equal("svc", File.ReadAllText(Path.Combine(target, "service", "svc.exe")));
        Assert.Equal("# Start", File.ReadAllText(Path.Combine(target, "Help", "01-start.md")));
        Assert.False(Directory.Exists(Path.Combine(target, "old")));
    }

    [Fact]
    public void Zip_ExtractFolder_ExtractsOnlyThatFolderWithoutItsPrefix()
    {
        var zip = CreateZip(("StartAsAdmin.exe", "app"), ("Help/01-start.md", "# Start"), ("Help\\02-faq.md", "# FAQ"));
        var target = _folder.File("help");

        new ZipInstallPayload(() => new MemoryStream(zip)).ExtractFolder("Help", target);

        Assert.Equal(["01-start.md", "02-faq.md"], Directory.GetFiles(target).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void Zip_EntryOutsideTarget_IsRejected()
    {
        var zip = CreateZip(("../evil.dll", "x"));
        var target = _folder.File("target");

        Assert.Throws<InvalidDataException>(() => new ZipInstallPayload(() => new MemoryStream(zip)).DeployTo(target));
        Assert.False(File.Exists(_folder.File("evil.dll")));
    }

    [Fact]
    public void Folder_DeployTo_MirrorsSourceFolder()
    {
        var source = Directory.CreateDirectory(_folder.File("source")).FullName;
        File.WriteAllText(Path.Combine(source, "app.dll"), "new");
        var target = Directory.CreateDirectory(_folder.File("target")).FullName;
        File.WriteAllText(Path.Combine(target, "stale.dll"), "old");

        new FolderInstallPayload(source).DeployTo(target);

        Assert.Equal(["app.dll"], Directory.GetFiles(target).Select(Path.GetFileName));
    }

    [Fact]
    public void Folder_DeployTo_SameFolder_LeavesItAlone()
    {
        var file = _folder.CreateFile("app.dll", "x");

        new FolderInstallPayload(_folder.Path + "\\").DeployTo(_folder.Path);

        Assert.True(File.Exists(file));
    }

    private static byte[] CreateZip(params (string Name, string Content)[] entries)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        return stream.ToArray();
    }
}
