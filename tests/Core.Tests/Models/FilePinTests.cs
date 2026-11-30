using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Tests.Models;

public sealed class FilePinTests
{
    private const string Publisher = "CN=Contoso Ltd, O=Contoso Ltd";
    private static readonly FilePin _signed = new(@"C:\x\Monitor.exe", "AA11", Publisher, "Monitor.exe");
    private static readonly FilePin _unsigned = new(@"C:\x\tool.exe", "AA11");

    [Fact]
    public void SameBytes_AreAccepted_CaseInsensitiveHash()
    {
        Assert.True(_unsigned.Accepts("aa11", null, null));
        Assert.True(_signed.Accepts("AA11", null, null));
    }

    [Fact]
    public void UnsignedPin_RejectsOtherBytesWhateverTheSignature() =>
        Assert.False(_unsigned.Accepts("BB22", Publisher, "tool.exe"));

    [Fact]
    public void SignedPin_AcceptsAnUpdateFromTheSamePublisherAndFile() =>
        Assert.True(_signed.Accepts("BB22", Publisher, "MONITOR.EXE"));

    [Theory]
    [InlineData(null, "Monitor.exe")] // no valid signature
    [InlineData("CN=Someone Else", "Monitor.exe")] // other publisher
    [InlineData(Publisher, "powershell.exe")] // other program of the same publisher
    [InlineData(Publisher, null)]
    public void SignedPin_RejectsAnythingElse(string? signer, string? originalFileName) =>
        Assert.False(_signed.Accepts("BB22", signer, originalFileName));

    [Fact]
    public void SignerWithoutOriginalFileName_NeverAcceptsOtherBytes() =>
        Assert.False((_signed with { OriginalFileName = null }).Accepts("BB22", Publisher, null));
}
