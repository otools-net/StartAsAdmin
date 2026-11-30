using System.Globalization;

namespace Otools.Net.StartAsAdmin.Core.Dashboard;

/// <summary>Formats durations the way Task Manager users expect.</summary>
public static class DurationFormatter
{
    public static string Format(TimeSpan? duration)
    {
        if (duration is not { } value)
        {
            return "—";
        }

        if (value < TimeSpan.FromSeconds(1))
        {
            return string.Create(CultureInfo.CurrentCulture, $"{value.TotalMilliseconds:0} ms");
        }

        if (value < TimeSpan.FromMinutes(1))
        {
            return string.Create(CultureInfo.CurrentCulture, $"{value.TotalSeconds:0.0} s");
        }

        return string.Create(CultureInfo.CurrentCulture, $"{(int)value.TotalMinutes} min {value.Seconds} s");
    }
}
