using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Otools.Net.StartAsAdmin.App.Converters;

/// <summary>Visible when the value is a non-empty string or collection.</summary>
public sealed class NotEmptyToVisibilityConverter : IValueConverter
{
    private static readonly NotEmptyToBooleanConverter _notEmpty = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        _notEmpty.Convert(value, typeof(bool), parameter, culture) is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
