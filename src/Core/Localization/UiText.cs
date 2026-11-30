using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Otools.Net.StartAsAdmin.Core.Localization;

/// <summary>Fills the placeholders of a translated resource text, formatting numbers and dates for the current culture.</summary>
public static class UiText
{
    [SuppressMessage("Performance", "CA1863:Use 'CompositeFormat'",
        Justification = "The format is a resource text that depends on the UI language, so there is no single format to cache.")]
    public static string Format(string format, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, format, args);
}
