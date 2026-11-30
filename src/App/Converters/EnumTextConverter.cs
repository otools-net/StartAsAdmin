using System.Globalization;
using System.Windows.Data;
using Otools.Net.StartAsAdmin.App.Resources;

namespace Otools.Net.StartAsAdmin.App.Converters;

/// <summary>
/// Shows an enum value (e.g. in a ComboBox) as the translated text <c>Enum_&lt;Type&gt;_&lt;Value&gt;</c> from
/// <see cref="Strings"/>; falls back to the value's name when there is no text for it.
/// </summary>
public sealed class EnumTextConverter : IValueConverter
{
    public static string KeyFor(Enum value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return $"Enum_{value.GetType().Name}_{value}";
    }

    public static string TextFor(Enum value) =>
        Strings.ResourceManager.GetString(KeyFor(value), CultureInfo.CurrentUICulture) ?? value.ToString();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Enum enumValue ? TextFor(enumValue) : value?.ToString() ?? string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
