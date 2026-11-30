using Otools.Net.StartAsAdmin.Infrastructure.Registry;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Registry;

public sealed class StartupApprovedValueTests
{
    [Fact]
    public void Parse_NullOrEmpty_MeansEnabled()
    {
        Assert.True(StartupApprovedValue.Parse(null).IsEnabled);
        Assert.True(StartupApprovedValue.Parse([]).IsEnabled);
    }

    [Theory]
    [InlineData(0x02, true)]
    [InlineData(0x06, true)]
    [InlineData(0x03, false)]
    [InlineData(0x07, false)]
    public void Parse_FirstByteOddMeansDisabled(byte marker, bool expectedEnabled)
    {
        var data = new byte[12];
        data[0] = marker;

        Assert.Equal(expectedEnabled, StartupApprovedValue.Parse(data).IsEnabled);
    }

    [Fact]
    public void Disabled_RoundTripsTimestamp()
    {
        var disabledAt = new DateTime(2026, 11, 30, 10, 15, 0, DateTimeKind.Utc);

        var parsed = StartupApprovedValue.Parse(StartupApprovedValue.Disabled(disabledAt).ToBytes());

        Assert.False(parsed.IsEnabled);
        Assert.Equal(disabledAt, parsed.DisabledAtUtc);
    }

    [Fact]
    public void Enabled_EncodesLikeTaskManager()
    {
        var bytes = StartupApprovedValue.Enabled.ToBytes();

        Assert.Equal(12, bytes.Length);
        Assert.Equal(0x02, bytes[0]);
        Assert.All(bytes.Skip(1), b => Assert.Equal(0, b));
    }

    [Fact]
    public void Parse_ShortDisabledValue_HasNoTimestamp() =>
        Assert.Null(StartupApprovedValue.Parse([0x03]).DisabledAtUtc);
}
