using System.Runtime.InteropServices;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Launching;

public sealed class LsaInteractiveLogonTests
{
    [Theory]
    [InlineData(@".\Admin", null)]
    [InlineData("Admin", null)]
    [InlineData(@"CORP\Admin", "CORP")]
    [InlineData("admin@corp.example", "")]
    public void LogonDomain_LocalBecomesMachineName_UpnBecomesEmpty(string accountName, string? expected)
    {
        var domain = LsaInteractiveLogon.LogonDomain(AccountName.Parse(accountName));

        Assert.Equal(expected ?? Environment.MachineName, domain);
    }

    [Fact]
    public void LogonBuffer_HoldsTheThreeStringsInsideTheBuffer()
    {
        using var buffer = KerbInteractiveLogonBuffer.Create("PC", "Master", "secret");
        var header = buffer.Header;

        Assert.Equal(KerbInteractiveLogon, header.MessageType);
        Assert.Equal("PC", KerbInteractiveLogonBuffer.Read(header.LogonDomainName));
        Assert.Equal("Master", KerbInteractiveLogonBuffer.Read(header.UserName));
        Assert.Equal("secret", KerbInteractiveLogonBuffer.Read(header.Password));
        AssertInside(buffer, header.LogonDomainName);
        AssertInside(buffer, header.UserName);
        AssertInside(buffer, header.Password);
        Assert.Equal(Marshal.SizeOf<KERB_INTERACTIVE_LOGON>() + ((2 + 6 + 6) * sizeof(char)), buffer.Length);
    }

    [Fact]
    public void LogonBuffer_EmptyDomain_HasNoPointer()
    {
        using var buffer = KerbInteractiveLogonBuffer.Create(string.Empty, "admin@corp.example", "secret");

        Assert.Equal(0, buffer.Header.LogonDomainName.Length);
        Assert.Equal(IntPtr.Zero, buffer.Header.LogonDomainName.Buffer);
        Assert.Equal("admin@corp.example", KerbInteractiveLogonBuffer.Read(buffer.Header.UserName));
    }

    [Fact]
    public void GetLogonSid_OfThisProcess_IsALogonSessionSid()
    {
        using var token = TokenOperations.OpenCurrentProcessToken(TOKEN_QUERY);

        var sid = TokenOperations.GetLogonSid(token);

        Assert.StartsWith("S-1-5-5-", sid.Value, StringComparison.Ordinal);
    }

    private static void AssertInside(KerbInteractiveLogonBuffer buffer, UNICODE_STRING value)
    {
        Assert.True(value.Buffer >= buffer.Pointer + Marshal.SizeOf<KERB_INTERACTIVE_LOGON>());
        Assert.True(value.Buffer + value.Length <= buffer.Pointer + buffer.Length);
    }
}
