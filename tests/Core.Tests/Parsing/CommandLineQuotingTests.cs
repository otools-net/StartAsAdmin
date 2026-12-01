using Otools.Net.StartAsAdmin.Core.Parsing;

namespace Otools.Net.StartAsAdmin.Core.Tests.Parsing;

public sealed class CommandLineQuotingTests
{
    [Theory]
    [InlineData("started", "started")]
    [InlineData(@"C:\Tools\app.exe", @"C:\Tools\app.exe")]
    [InlineData("", "\"\"")]
    [InlineData("Core Temp", "\"Core Temp\"")]
    [InlineData(@"C:\Program Files\App\", "\"C:\\Program Files\\App\\\\\"")]
    [InlineData("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [InlineData(@"a\""b", "\"a\\\\\\\"b\"")]
    [InlineData(@"a\b c", "\"a\\b c\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    public void QuoteArgument_FollowsTheWindowsRules(string argument, string expected) =>
        Assert.Equal(expected, CommandLineQuoting.QuoteArgument(argument));

    [Fact]
    public void Join_SeparatesArgumentsWithSpaces() =>
        Assert.Equal(
            "\"C:\\Program Files\\StartAsAdmin.exe\" --notify failed \"Core Temp\" \"The \\\"file\\\" is missing.\"",
            CommandLineQuoting.Join([@"C:\Program Files\StartAsAdmin.exe", "--notify", "failed", "Core Temp", "The \"file\" is missing."]));
}
