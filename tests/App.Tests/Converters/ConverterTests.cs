using System.Globalization;
using System.Windows;
using Otools.Net.StartAsAdmin.App.Converters;

namespace Otools.Net.StartAsAdmin.App.Tests.Converters;

public sealed class ConverterTests
{
    private static readonly CultureInfo _culture = CultureInfo.InvariantCulture;

    [Theory]
    [InlineData(true, Visibility.Collapsed)]
    [InlineData(false, Visibility.Visible)]
    public void InverseBoolToVisibility(bool value, Visibility expected) =>
        Assert.Equal(expected, new InverseBooleanToVisibilityConverter().Convert(value, typeof(Visibility), null!, _culture));

    [Fact]
    public void NotEmptyToBoolean_HandlesStringsCollectionsAndNull()
    {
        var converter = new NotEmptyToBooleanConverter();

        Assert.False(IsNotEmpty(converter, null!));
        Assert.False(IsNotEmpty(converter, "  "));
        Assert.True(IsNotEmpty(converter, "error"));
        Assert.False(IsNotEmpty(converter, new List<int>()));
        Assert.True(IsNotEmpty(converter, new List<int> { 1 }));
    }

    private static bool IsNotEmpty(NotEmptyToBooleanConverter converter, object value) =>
        (bool)converter.Convert(value, typeof(bool), null!, _culture);

    [Fact]
    public void NotEmptyToVisibility_MapsToVisibility()
    {
        var converter = new NotEmptyToVisibilityConverter();

        Assert.Equal(Visibility.Visible, converter.Convert("x", typeof(Visibility), null!, _culture));
        Assert.Equal(Visibility.Collapsed, converter.Convert(string.Empty, typeof(Visibility), null!, _culture));
    }
}
