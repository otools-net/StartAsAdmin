using Otools.Net.StartAsAdmin.Infrastructure.Diagnostics;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Diagnostics;

public sealed class BootEventParserTests
{
    private const string ValidEvent = """
        <Event xmlns="http://schemas.microsoft.com/win/2004/08/events/event">
          <System>
            <EventID>100</EventID>
            <TimeCreated SystemTime="2026-11-30T07:59:12.1234567Z" />
          </System>
          <EventData>
            <Data Name="BootTsVersion">2</Data>
            <Data Name="BootTime">45210</Data>
            <Data Name="MainPathBootTime">18200</Data>
            <Data Name="BootPostBootTime">27010</Data>
          </EventData>
        </Event>
        """;

    [Fact]
    public void Parse_ValidEvent_ReturnsDurations()
    {
        var record = BootEventParser.Parse(ValidEvent);

        Assert.NotNull(record);
        Assert.Equal(TimeSpan.FromMilliseconds(45210), record.TotalDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(18200), record.MainPathDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(27010), record.PostBootDuration);
        Assert.Equal(new DateTimeOffset(2026, 11, 30, 7, 59, 12, TimeSpan.Zero), record.BootTime.AddTicks(-record.BootTime.Ticks % TimeSpan.TicksPerSecond));
    }

    [Fact]
    public void Parse_MissingField_ReturnsNull() =>
        Assert.Null(BootEventParser.Parse(ValidEvent.Replace("<Data Name=\"MainPathBootTime\">18200</Data>", "", StringComparison.Ordinal)));

    [Fact]
    public void Parse_NonNumericField_ReturnsNull() =>
        Assert.Null(BootEventParser.Parse(ValidEvent.Replace(">45210<", ">n/a<", StringComparison.Ordinal)));

    [Fact]
    public void Reader_WithoutAdminRights_ReturnsListWithoutThrowing()
    {
        var boots = new BootPerformanceReader().GetRecentBoots(5);

        Assert.True(boots.Count <= 5);
    }
}
