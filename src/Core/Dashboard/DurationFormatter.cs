using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Resources;

namespace Otools.Net.StartAsAdmin.Core.Dashboard;

/// <summary>Formats durations the way Task Manager users expect, with units in the UI language.</summary>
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
            return UiText.Format(CoreStrings.Duration_Milliseconds, value.TotalMilliseconds);
        }

        if (value < TimeSpan.FromMinutes(1))
        {
            return UiText.Format(CoreStrings.Duration_Seconds, value.TotalSeconds);
        }

        return UiText.Format(CoreStrings.Duration_MinutesSeconds, (int)value.TotalMinutes, value.Seconds);
    }
}
