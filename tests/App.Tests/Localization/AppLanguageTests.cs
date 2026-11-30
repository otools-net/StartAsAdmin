using System.Globalization;
using Otools.Net.StartAsAdmin.App.Converters;
using Otools.Net.StartAsAdmin.App.Services;
using Otools.Net.StartAsAdmin.App.ViewModels;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.Localization;

public sealed class AppLanguageTests
{
    private static readonly CultureInfo _german = CultureInfo.GetCultureInfo("de-DE");

    [Fact]
    public void Resolve_SavedChoice_WinsOverEverythingElse() =>
        Assert.Equal("ru", AppLanguage.Resolve("ru", "es", CultureInfo.GetCultureInfo("en-US")).Name);

    [Fact]
    public void Resolve_NoSavedChoice_UsesTheLanguagePassedOnRestart() =>
        Assert.Equal("es", AppLanguage.Resolve(null, "es", _german).Name);

    [Fact]
    public void Resolve_NothingChosen_FollowsWindows() =>
        Assert.Equal("es", AppLanguage.Resolve(null, null, CultureInfo.GetCultureInfo("es-MX")).Name);

    [Fact]
    public void Resolve_UnsupportedValuesEverywhere_FallsBackToEnglish() =>
        Assert.Equal("en", AppLanguage.Resolve("xx", "garbage", _german).Name);

    [Fact]
    public void Arguments_Language_IsParsedAndNormalised() =>
        Assert.Equal("es", AppArguments.Parse(["--language", "es-ES"]).Language);

    [Fact]
    public void Arguments_UnsupportedLanguage_IsIgnored() =>
        Assert.Null(AppArguments.Parse(["--language", "de"]).Language);

    [Fact]
    public void ForElevatedRestart_PassesTheLanguage_AndRoundTrips()
    {
        var restart = AppArguments.ForElevatedRestart("S-1-5-21-7", StartAction.None, "ru-RU");

        Assert.Equal(["--interactive-user-sid", "S-1-5-21-7", "--language", "ru"], restart);
        Assert.Equal("ru", AppArguments.Parse(restart).Language);
    }

    [Fact]
    public void LanguageOptions_StartWithWindowsDefault_ThenEachLanguageInItsOwnWords()
    {
        var options = LanguageOption.All();

        Assert.Null(options[0].Code);
        Assert.Equal(["English", "Español", "Русский"], options.Skip(1).Select(o => o.Name));
        Assert.Equal(["en", "es", "ru"], options.Skip(1).Select(o => o.Code));
    }

    public static TheoryData<Enum> DisplayedEnumValues()
    {
        var data = new TheoryData<Enum>();
        foreach (var value in Enum.GetValues<AppThemePreference>())
        {
            data.Add(value);
        }

        foreach (var value in Enum.GetValues<StartupSourceFilter>())
        {
            data.Add(value);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(DisplayedEnumValues))]
    public void EnumText_EveryValueShownInTheUi_HasAText(Enum value) =>
        Assert.NotNull(Resources.Strings.ResourceManager.GetString(EnumTextConverter.KeyFor(value), CultureInfo.InvariantCulture));

    [Fact]
    public void EnumText_ConvertsToTheTranslatedText()
    {
        var converter = new EnumTextConverter();

        Assert.Equal("Same as Windows", converter.Convert(AppThemePreference.System, typeof(string), null!, CultureInfo.InvariantCulture));
        Assert.Equal("plain", converter.Convert("plain", typeof(string), null!, CultureInfo.InvariantCulture));
    }
}
