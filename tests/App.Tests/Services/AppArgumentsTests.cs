using Otools.Net.StartAsAdmin.App.Services;

namespace Otools.Net.StartAsAdmin.App.Tests.Services;

public sealed class AppArgumentsTests
{
    [Fact]
    public void Parse_NoArguments_HasDefaults()
    {
        var args = AppArguments.Parse([]);

        Assert.Null(args.InteractiveUserSid);
        Assert.Equal(StartAction.None, args.StartAction);
    }

    [Fact]
    public void ForElevatedRestart_RoundTripsThroughParse()
    {
        var restart = AppArguments.ForElevatedRestart("S-1-5-21-42", StartAction.FirstRunWizard);

        var parsed = AppArguments.Parse(restart);

        Assert.Equal("S-1-5-21-42", parsed.InteractiveUserSid);
        Assert.Equal(StartAction.FirstRunWizard, parsed.StartAction);
    }

    [Fact]
    public void FirstRunWelcome_RoundTripsThroughParse() =>
        Assert.Equal(
            StartAction.FirstRunWizardWelcome,
            AppArguments.Parse(AppArguments.ForElevatedRestart("S-1-5-21-42", StartAction.FirstRunWizardWelcome)).StartAction);

    [Fact]
    public void Parse_UnknownOpenValue_OpensNothing() =>
        Assert.Equal(StartAction.None, AppArguments.Parse(["--open", "elsewhere"]).StartAction);

    [Fact]
    public void Parse_IgnoresValuesThatAreNotSids() =>
        Assert.Null(AppArguments.Parse(["--interactive-user-sid", "C:\\evil"]).InteractiveUserSid);

    [Fact]
    public void Parse_IsCaseInsensitive() =>
        Assert.Equal(StartAction.FirstRunWizard, AppArguments.Parse(["--OPEN", "First-Run"]).StartAction);

    [Fact]
    public void ForElevatedRestart_WithoutAction_OnlyPassesSid() =>
        Assert.Equal(["--interactive-user-sid", "S-1-5-21-1"], AppArguments.ForElevatedRestart("S-1-5-21-1", StartAction.None));
}
