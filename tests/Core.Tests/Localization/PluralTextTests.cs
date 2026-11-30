using System.Globalization;
using Otools.Net.StartAsAdmin.Core.Localization;

namespace Otools.Net.StartAsAdmin.Core.Tests.Localization;

public sealed class PluralTextTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(21, 0)]
    [InlineData(101, 0)]
    [InlineData(2, 1)]
    [InlineData(4, 1)]
    [InlineData(22, 1)]
    [InlineData(0, 2)]
    [InlineData(5, 2)]
    [InlineData(11, 2)]
    [InlineData(12, 2)]
    [InlineData(14, 2)]
    [InlineData(111, 2)]
    [InlineData(25, 2)]
    public void Russian_UsesOneFewMany(long count, int expectedForm) =>
        Assert.Equal(expectedForm, PluralText.FormIndex(count, UiLanguages.Russian));

    [Theory]
    [InlineData(UiLanguages.English, 1, 0)]
    [InlineData(UiLanguages.English, 0, 1)]
    [InlineData(UiLanguages.English, 2, 1)]
    [InlineData(UiLanguages.Spanish, 1, 0)]
    [InlineData(UiLanguages.Spanish, 21, 1)]
    public void EnglishAndSpanish_UseOneOther(string language, long count, int expectedForm) =>
        Assert.Equal(expectedForm, PluralText.FormIndex(count, language));

    [Fact]
    public void Format_PicksTheFormOfTheUiLanguage_AndFillsTheCount()
    {
        const string forms = "{0} задача|{0} задачи|{0} задач";
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
        try
        {
            Assert.Equal("21 задача", PluralText.Format(forms, 21));
            Assert.Equal("3 задачи", PluralText.Format(forms, 3));
            Assert.Equal("11 задач", PluralText.Format(forms, 11));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Format_WithFewerFormsThanTheLanguageHas_UsesTheLastForm() =>
        Assert.Equal("7 items", PluralText.Format("{0} item|{0} items", 7));

    [Fact]
    public void Format_WithASingleForm_AlwaysUsesIt() =>
        Assert.Equal("Total: 1", PluralText.Format("Total: {0}", 1));
}
