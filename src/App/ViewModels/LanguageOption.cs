using System.Globalization;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>One entry of the language list in Settings.</summary>
/// <param name="Code">Two-letter language code, or null to follow the Windows display language.</param>
/// <param name="Name">Shown in the list: each language in its own words, so it can be found in any UI language.</param>
public sealed record LanguageOption(string? Code, string Name)
{
    public static IReadOnlyList<LanguageOption> All() =>
    [
        new(null, Strings.Settings_LanguageWindows),
        .. UiLanguages.All.Select(code => new LanguageOption(code, NativeName(code))),
    ];

    private static string NativeName(string code)
    {
        var culture = CultureInfo.GetCultureInfo(code);
        return culture.TextInfo.ToUpper(culture.NativeName[0]) + culture.NativeName[1..];
    }
}
