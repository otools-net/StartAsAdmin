using Otools.Net.StartAsAdmin.Core.Parsing;

namespace Otools.Net.StartAsAdmin.Core.Tests.Parsing;

public sealed class AccountNameTests
{
    [Theory]
    [InlineData("CONTOSO\\jane", "CONTOSO", "jane")]
    [InlineData(".\\Admin", ".", "Admin")]
    [InlineData("Admin", ".", "Admin")]
    [InlineData("  Admin  ", ".", "Admin")]
    [InlineData("jane@contoso.com", null, "jane@contoso.com")]
    public void Parse_SplitsDomainAndUser(string input, string? expectedDomain, string expectedUser)
    {
        var account = AccountName.Parse(input);

        Assert.Equal(expectedDomain, account.Domain);
        Assert.Equal(expectedUser, account.User);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_RejectsEmptyNames(string input) =>
        Assert.ThrowsAny<ArgumentException>(() => AccountName.Parse(input));

    [Fact]
    public void ToKey_TreatsLocalMachineNameAndDotAsSameAccount()
    {
        var withDot = AccountName.Parse(".\\admin");
        var withMachine = AccountName.Parse($"{Environment.MachineName}\\Admin");
        var bare = AccountName.Parse("ADMIN");

        Assert.Equal(withDot.ToKey(), withMachine.ToKey());
        Assert.Equal(withDot.ToKey(), bare.ToKey());
    }

    [Fact]
    public void ToString_RoundTripsDomainForm() =>
        Assert.Equal("CONTOSO\\jane", AccountName.Parse("CONTOSO\\jane").ToString());

    [Theory]
    [InlineData(".\\Admin", "Admin")]
    [InlineData("Admin", "Admin")]
    [InlineData("CONTOSO\\jane", "CONTOSO\\jane")]
    [InlineData("jane@contoso.com", "jane@contoso.com")]
    [InlineData("", "")]
    public void Shorten_DropsOnlyThisComputer(string input, string expected) =>
        Assert.Equal(expected, AccountName.Shorten(input));

    [Fact]
    public void Shorten_DropsThisComputersName()
    {
        var full = $"{Environment.MachineName}\\Admin";

        Assert.Equal("Admin", AccountName.Shorten(full));
        Assert.Equal(AccountName.Parse(full).ToKey(), AccountName.Parse(AccountName.Shorten(full)).ToKey());
    }
}
