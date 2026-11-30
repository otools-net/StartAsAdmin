using System.Security.Principal;
using Otools.Net.StartAsAdmin.Infrastructure.Security;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Security;

public sealed class WindowsSecurityTests
{
    [Fact]
    public void CurrentUserSid_MatchesWindowsIdentity()
    {
        using var identity = WindowsIdentity.GetCurrent();

        Assert.Equal(identity.User!.Value, CurrentProcessSecurity.CurrentUserSid());
    }

    [Fact]
    public void IsLocalSystem_IsFalseForTestRunner() => Assert.False(CurrentProcessSecurity.IsLocalSystem());

    [Fact]
    public void Verify_UnknownAccount_ReturnsReadableError()
    {
        // A random, non-existent account: never risks locking out a real one.
        var error = new WindowsCredentialVerifier().Verify($@".\nobody-{Guid.NewGuid():N}"[..20], "wrong");

        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}
