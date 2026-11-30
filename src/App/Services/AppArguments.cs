using Otools.Net.StartAsAdmin.Core;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Command-line options of the app.</summary>
/// <param name="InteractiveUserSid">SID of the signed-in (non-admin) user, passed when the app restarts elevated.</param>
/// <param name="StartAction">What to open right after start-up.</param>
public sealed record AppArguments(string? InteractiveUserSid, StartAction StartAction)
{
    public const string OpenSwitch = "--open";
    public const string FirstRunValue = "first-run";

    public static AppArguments Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string? sid = null;
        var action = StartAction.None;
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (IsSwitch(args[i], ServiceIdentity.InteractiveUserSidSwitch) && LooksLikeSid(args[i + 1]))
            {
                sid = args[i + 1];
            }
            else if (IsSwitch(args[i], OpenSwitch) && string.Equals(args[i + 1], FirstRunValue, StringComparison.OrdinalIgnoreCase))
            {
                action = StartAction.FirstRunWizard;
            }
        }

        return new AppArguments(sid, action);
    }

    /// <summary>Arguments for restarting elevated while remembering who the real user is.</summary>
    public static IReadOnlyList<string> ForElevatedRestart(string interactiveUserSid, StartAction action)
    {
        var args = new List<string> { ServiceIdentity.InteractiveUserSidSwitch, interactiveUserSid };
        if (action == StartAction.FirstRunWizard)
        {
            args.Add(OpenSwitch);
            args.Add(FirstRunValue);
        }

        return args;
    }

    private static bool IsSwitch(string value, string expected) => string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private static bool LooksLikeSid(string value) => value.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase);
}
