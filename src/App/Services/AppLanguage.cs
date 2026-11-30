using System.Globalization;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>
/// Chooses the UI language once at start-up (texts are read when windows are built, so a change needs a restart).
/// Number and date formats keep following the user's regional settings (<see cref="CultureInfo.CurrentCulture"/>).
/// </summary>
public static class AppLanguage
{
    /// <summary>
    /// The language chosen in Settings; otherwise the one passed by the instance that restarted this one elevated
    /// (the elevated copy runs as the Admin account, whose Windows display language may differ); otherwise the
    /// Windows display language, or English when StartAsAdmin is not translated into it.
    /// </summary>
    public static CultureInfo Resolve(string? saved, string? passed, CultureInfo windowsLanguage) =>
        UiLanguages.Find(saved) ?? UiLanguages.Find(passed) ?? UiLanguages.Closest(windowsLanguage);

    public static void Apply(CultureInfo language)
    {
        CultureInfo.CurrentUICulture = language;
        CultureInfo.DefaultThreadCurrentUICulture = language;
    }
}
