using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Security;

/// <summary>
/// Uses the .NET host (<c>dotnet.exe</c>), which carries an embedded Microsoft signature and is present wherever
/// these tests run. Copies keep the signature; changing one byte breaks it.
/// </summary>
public sealed class AuthenticodePinningTests : IDisposable
{
    private static readonly string _dotnetFolder = Path.GetDirectoryName(Environment.ProcessPath!) is { } folder
        && File.Exists(Path.Combine(folder, "dotnet.exe"))
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");

    private static readonly string _signedExe = Path.Combine(_dotnetFolder, "dotnet.exe");

    private readonly ExecutableTrustChecker _checker = new();
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Signer_OfAnEmbeddedSignedFile_IsTheVerifiedPublisher()
    {
        var copy = CopySigned("app.exe");
        using var stream = new FileStream(copy, FileMode.Open, FileAccess.Read, FileShare.Read);

        var signer = AuthenticodeSigner.TryGet(stream);

        Assert.NotNull(signer);
        Assert.Contains("Microsoft", signer.Subject, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(signer.OriginalFileName));
    }

    [Fact]
    public void Signer_OfUnsignedOrCatalogSignedFile_IsNull()
    {
        var unsigned = _folder.CreateFile("plain.exe", "MZ not really");
        var catalogSigned = Path.Combine(Environment.SystemDirectory, "notepad.exe");

        Assert.Null(SignerOf(unsigned));
        Assert.Null(SignerOf(catalogSigned));
    }

    [Fact]
    public void Signer_OfATamperedCopy_IsNull()
    {
        var copy = CopySigned("app.exe");
        Corrupt(copy);

        Assert.Null(SignerOf(copy));
    }

    [Fact]
    public void Pin_SignedProgram_RecordsThePublisher()
    {
        var copy = CopySigned("app.exe");

        var pin = Assert.Single(_checker.Pin(Task(copy)));

        Assert.NotNull(pin.Signer);
        Assert.NotNull(pin.OriginalFileName);
    }

    [Fact]
    public void Verify_UpdateSignedByTheSamePublisher_IsAccepted()
    {
        var copy = CopySigned("app.exe");
        var pin = Assert.Single(_checker.Pin(Task(copy)));
        // Same signer and file name, different bytes: what a program update looks like.
        var task = Task(copy) with { AllowUntrustedLocation = true, Pins = [pin with { Sha256 = "00" }] };

        using var check = _checker.VerifyPins(task);

        Assert.Null(check.BlockReason);
    }

    [Fact]
    public void Verify_TamperedSignedProgram_IsBlocked()
    {
        var copy = CopySigned("app.exe");
        var task = Pinned(Task(copy));
        Corrupt(copy);

        using var check = _checker.VerifyPins(task);

        Assert.NotNull(check.BlockReason);
    }

    [Fact]
    public void Verify_OtherProgramOfTheSamePublisher_IsBlocked()
    {
        var copy = CopySigned("app.exe");
        var task = Pinned(Task(copy));
        var otherSigned = Directory.GetFiles(Path.Combine(_dotnetFolder, "host", "fxr"), "hostfxr.dll", SearchOption.AllDirectories)[0];
        File.Copy(otherSigned, copy, overwrite: true);

        using var check = _checker.VerifyPins(task);

        Assert.NotNull(check.BlockReason);
    }

    private string CopySigned(string name)
    {
        var copy = _folder.File(name);
        File.Copy(_signedExe, copy);
        return copy;
    }

    private static void Corrupt(string path)
    {
        var bytes = File.ReadAllBytes(path);
        bytes[bytes.Length / 2] ^= 0xFF;
        File.WriteAllBytes(path, bytes);
    }

    private static SignerIdentity? SignerOf(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return AuthenticodeSigner.TryGet(stream);
    }

    private ManagedTask Pinned(ManagedTask task) => task with { AllowUntrustedLocation = true, Pins = _checker.Pin(task) };

    private static ManagedTask Task(string executable) => new() { Name = "Probe", ExecutablePath = executable };
}
