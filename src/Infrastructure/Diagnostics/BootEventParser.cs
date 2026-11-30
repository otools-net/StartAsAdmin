using System.Globalization;
using System.Xml.Linq;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Diagnostics;

/// <summary>Turns the XML of a Diagnostics-Performance event 100 into a <see cref="BootRecord"/>.</summary>
public static class BootEventParser
{
    private static readonly XNamespace _eventNamespace = "http://schemas.microsoft.com/win/2004/08/events/event";

    /// <summary>Returns null when the XML does not contain the expected fields.</summary>
    public static BootRecord? Parse(string eventXml)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventXml);
        var document = XDocument.Parse(eventXml);
        var timeCreated = document.Descendants(_eventNamespace + "TimeCreated").FirstOrDefault()?.Attribute("SystemTime")?.Value;
        var data = document.Descendants(_eventNamespace + "Data")
            .Where(d => d.Attribute("Name") is not null)
            .ToDictionary(d => d.Attribute("Name")!.Value, d => d.Value, StringComparer.OrdinalIgnoreCase);

        if (timeCreated is null
            || !TryGetMilliseconds(data, "BootTime", out var total)
            || !TryGetMilliseconds(data, "MainPathBootTime", out var mainPath)
            || !TryGetMilliseconds(data, "BootPostBootTime", out var postBoot))
        {
            return null;
        }

        var bootTime = DateTimeOffset.Parse(timeCreated, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        return new BootRecord(bootTime, total, mainPath, postBoot);
    }

    private static bool TryGetMilliseconds(Dictionary<string, string> data, string name, out TimeSpan value)
    {
        value = TimeSpan.Zero;
        if (!data.TryGetValue(name, out var raw) || !long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var milliseconds))
        {
            return false;
        }

        value = TimeSpan.FromMilliseconds(milliseconds);
        return true;
    }
}
