namespace Otools.Net.StartAsAdmin.Core.Tests;

public sealed class ProductVersionTests
{
    [Theory]
    [InlineData("1.2.0", "1.2.0")]
    [InlineData("1.2.0+0a1b2c3", "1.2.0")]
    [InlineData("1.3.0-alpha.0.4+0a1b2c3.0a1b2c3", "1.3.0-alpha.0.4")]
    public void WithoutMetadata_DropsBuildMetadata(string version, string expected) =>
        Assert.Equal(expected, ProductVersion.WithoutMetadata(version));

    [Fact]
    public void Of_ReturnsSemVerOfTheBuild()
    {
        var version = ProductVersion.Of(typeof(ProductVersion).Assembly);

        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$", version);
        Assert.DoesNotContain('+', version);
    }
}
