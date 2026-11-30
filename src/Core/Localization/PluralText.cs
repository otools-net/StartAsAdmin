using System.Globalization;

namespace Otools.Net.StartAsAdmin.Core.Localization;

/// <summary>
/// Picks the plural form of a resource text for a count. Plural texts hold their forms separated by
/// <c>|</c> in CLDR order: English and Spanish "one|other", Russian "one|few|many"
/// (1 задача · 2 задачи · 5 задач · 21 задача). <c>{0}</c> in the chosen form is replaced by the count.
/// </summary>
public static class PluralText
{
    public const char Separator = '|';

    /// <summary>The form for <paramref name="count"/> in the UI language (<see cref="CultureInfo.CurrentUICulture"/>).</summary>
    public static string Format(string forms, long count)
    {
        ArgumentNullException.ThrowIfNull(forms);
        var options = forms.Split(Separator);
        var index = Math.Min(FormIndex(count, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName), options.Length - 1);
        return UiText.Format(options[index], count);
    }

    /// <summary>CLDR cardinal rules for integers; languages without a rule use one/other.</summary>
    internal static int FormIndex(long count, string twoLetterLanguage)
    {
        var n = Math.Abs(count);
        if (twoLetterLanguage != UiLanguages.Russian)
        {
            return n == 1 ? 0 : 1;
        }

        var lastDigit = n % 10;
        var lastTwoDigits = n % 100;
        if (lastDigit == 1 && lastTwoDigits != 11)
        {
            return 0;
        }

        return lastDigit is >= 2 and <= 4 && lastTwoDigits is < 12 or > 14 ? 1 : 2;
    }
}
