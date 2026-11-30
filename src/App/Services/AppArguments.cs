using Otools.Net.StartAsAdmin.Core;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Command-line options of the app.</summary>
/// <param name="InteractiveUserSid">SID of the signed-in (non-admin) user, passed when the app restarts elevated.</param>
/// <param name="StartAction">What to open right after start-up.</param>
/// <param name="Language">UI language of the instance that restarted this one (see <see cref="AppLanguage.Resolve"/>).</param>
public sealed record AppArguments(string? InteractiveUserSid, StartAction StartAction, string? Language = null)
{
    public const string OpenSwitch = "--open";
    public const string FirstRunValue = "first-run";
    public const string FirstRunWelcomeValue = "first-run-welcome";
    public const string LanguageSwitch = "--language";

    public static AppArguments Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string? sid = null;
        string? language = null;
        var action = StartAction.None;
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (IsSwitch(args[i], ServiceIdentity.InteractiveUserSidSwitch) && LooksLikeSid(args[i + 1]))
            {
                sid = args[i + 1];
            }
            else if (IsSwitch(args[i], OpenSwitch) && ActionFor(args[i + 1]) is { } open)
            {
                action = open;
            }
            else if (IsSwitch(args[i], LanguageSwitch) && UiLanguages.Find(args[i + 1]) is { } culture)
            {
                language = culture.Name;
            }
        }

        return new AppArguments(sid, action, language);
    }

    /// <summary>Arguments for restarting (elevated) while remembering who the real user is and the UI language.</summary>
    public static IReadOnlyList<string> ForElevatedRestart(string interactiveUserSid, StartAction action, string? language = null)
    {
        var args = new List<string> { ServiceIdentity.InteractiveUserSidSwitch, interactiveUserSid };
        if (UiLanguages.Find(language) is { } culture)
        {
            args.Add(LanguageSwitch);
            args.Add(culture.Name);
        }

        if (ValueFor(action) is { } open)
        {
            args.Add(OpenSwitch);
            args.Add(open);
        }

        return args;
    }

    private static StartAction? ActionFor(string value) => value.ToUpperInvariant() switch
    {
        "FIRST-RUN" => StartAction.FirstRunWizard,
        "FIRST-RUN-WELCOME" => StartAction.FirstRunWizardWelcome,
        _ => null,
    };

    private static string? ValueFor(StartAction action) => action switch
    {
        StartAction.FirstRunWizard => FirstRunValue,
        StartAction.FirstRunWizardWelcome => FirstRunWelcomeValue,
        _ => null,
    };

    private static bool IsSwitch(string value, string expected) => string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private static bool LooksLikeSid(string value) => value.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase);
}
