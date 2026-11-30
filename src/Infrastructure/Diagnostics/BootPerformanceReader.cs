using System.Diagnostics.Eventing.Reader;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Infrastructure.Diagnostics;

/// <summary>
/// Reads boot durations from <c>Microsoft-Windows-Diagnostics-Performance/Operational</c> (event 100).
/// The log needs administrator rights, so the service reads it on behalf of the app.
/// </summary>
public sealed class BootPerformanceReader : IBootPerformanceReader
{
    private const string LogName = "Microsoft-Windows-Diagnostics-Performance/Operational";
    private const string BootEventQuery = "*[System[(EventID=100)]]";

    public IReadOnlyList<BootRecord> GetRecentBoots(int maxCount)
    {
        var records = new List<BootRecord>();
        try
        {
            var query = new EventLogQuery(LogName, PathType.LogName, BootEventQuery) { ReverseDirection = true };
            using var reader = new EventLogReader(query);
            while (records.Count < maxCount && reader.ReadEvent() is { } eventRecord)
            {
                using (eventRecord)
                {
                    AddIfParsed(records, eventRecord.ToXml());
                }
            }
        }
        catch (Exception ex) when (ex is EventLogException or UnauthorizedAccessException)
        {
            // Not readable (no admin rights or log disabled): the dashboard shows "not available".
        }

        return records;
    }

    private static void AddIfParsed(List<BootRecord> records, string xml)
    {
        if (BootEventParser.Parse(xml) is { } record)
        {
            records.Add(record);
        }
    }
}
