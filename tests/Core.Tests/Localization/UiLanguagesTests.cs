using System.Globalization;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.Core.Tests.Localization;

public sealed class UiLanguagesTests
{
    [Theory]
    [InlineData("en", "en")]
    [InlineData("en-GB", "en")]
    [InlineData("es-MX", "es")]
    [InlineData(" ru-RU ", "ru")]
    [InlineData("RU", "ru")]
    public void Find_SupportedLanguage_ReturnsItsNeutralCulture(string name, string expected) =>
        Assert.Equal(expected, UiLanguages.Find(name)?.Name);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("de-DE")]
    [InlineData("not a culture!")]
    [InlineData("../../x")]
    public void Find_UnsupportedOrMalformed_ReturnsNull(string? name) =>
        Assert.Null(UiLanguages.Find(name));

    [Fact]
    public void Closest_UntranslatedWindowsLanguage_FallsBackToEnglish() =>
        Assert.Equal("en", UiLanguages.Closest(CultureInfo.GetCultureInfo("de-DE")).Name);

    [Fact]
    public void Closest_TranslatedRegionalLanguage_ReturnsTheLanguage() =>
        Assert.Equal("es", UiLanguages.Closest(CultureInfo.GetCultureInfo("es-AR")).Name);
}
