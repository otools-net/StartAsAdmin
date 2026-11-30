using System.Globalization;

namespace Otools.Net.StartAsAdmin.Core.Localization;

/// <summary>
/// Languages the user interface is translated into. English is the neutral (fallback) language of every
/// resource file; the others ship as satellite assemblies and as a translated user guide (<c>Help\&lt;code&gt;\</c>).
/// </summary>
public static class UiLanguages
{
    public const string English = "en";
    public const string Spanish = "es";
    public const string Russian = "ru";

    /// <summary>Two-letter codes in the order they are offered in Settings.</summary>
    public static IReadOnlyList<string> All { get; } = [English, Spanish, Russian];

    /// <summary>
    /// The supported neutral culture for <paramref name="name"/> ("es-MX" → "es"), or null when the name is empty,
    /// malformed or not a supported language. Names come from settings files, the command line and pipe clients,
    /// so anything unexpected is ignored rather than trusted.
    /// </summary>
    public static CultureInfo? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            var language = CultureInfo.GetCultureInfo(name.Trim()).TwoLetterISOLanguageName;
            return All.Contains(language, StringComparer.Ordinal) ? CultureInfo.GetCultureInfo(language) : null;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The supported language closest to <paramref name="culture"/>, falling back to English.</summary>
    public static CultureInfo Closest(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return Find(culture.Name) ?? CultureInfo.GetCultureInfo(English);
    }
}
