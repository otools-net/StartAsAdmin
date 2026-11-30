using Otools.Net.StartAsAdmin.Infrastructure.Security;
using Otools.Net.StartAsAdmin.Infrastructure.Tests.TestSupport;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Security;

public sealed class DpapiCredentialVaultTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly DpapiCredentialVault _vault;

    public DpapiCredentialVaultTests() => _vault = new DpapiCredentialVault(_folder.File(@"secure\credentials.json"));

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Save_ThenTryGetPassword_ReturnsPassword()
    {
        _vault.Save(@".\Admin", "S3cret!");

        Assert.Equal("S3cret!", _vault.TryGetPassword(@".\Admin"));
    }

    [Fact]
    public void Lookup_IsCaseInsensitiveAndTreatsBareNameAsLocal()
    {
        _vault.Save(@".\Admin", "pw");

        Assert.True(_vault.Contains("admin"));
        Assert.Equal("pw", _vault.TryGetPassword($@"{Environment.MachineName}\ADMIN"));
    }

    [Fact]
    public void File_DoesNotContainPlainTextPassword()
    {
        _vault.Save(@".\Admin", "VeryVisiblePassword");

        var contents = File.ReadAllText(_folder.File(@"secure\credentials.json"));

        Assert.DoesNotContain("VeryVisiblePassword", contents, StringComparison.Ordinal);
    }

    [Fact]
    public void Remove_DeletesCredential()
    {
        _vault.Save(@".\Admin", "pw");

        Assert.True(_vault.Remove(@".\Admin"));
        Assert.False(_vault.Remove(@".\Admin"));
        Assert.Null(_vault.TryGetPassword(@".\Admin"));
    }

    [Fact]
    public void GetAccountNames_ReturnsNamesAsEntered()
    {
        _vault.Save(@".\Admin", "a");
        _vault.Save(@"CONTOSO\ops", "b");

        Assert.Equal([@".\Admin", @"CONTOSO\ops"], _vault.GetAccountNames());
    }

    [Fact]
    public void Save_SameAccountTwice_KeepsLatestPassword()
    {
        _vault.Save(@".\Admin", "old");
        _vault.Save("Admin", "new");

        Assert.Equal("new", _vault.TryGetPassword(@".\Admin"));
        Assert.Single(_vault.GetAccountNames());
    }
}
