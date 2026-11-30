using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace Otools.Net.StartAsAdmin.App.Converters;

/// <summary>True when the value is a non-empty string or collection (used for InfoBar.IsOpen).</summary>
public sealed class NotEmptyToBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        string text => !string.IsNullOrWhiteSpace(text),
        ICollection collection => collection.Count > 0,
        null => false,
        _ => true,
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
