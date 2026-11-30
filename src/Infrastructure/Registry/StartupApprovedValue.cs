using System.Buffers.Binary;

namespace Otools.Net.StartAsAdmin.Infrastructure.Registry;

/// <summary>
/// The binary value Windows (Task Manager) stores under <c>Explorer\StartupApproved\*</c> to enable or
/// disable a startup entry. Layout: byte 0 = state (even = enabled, odd = disabled),
/// bytes 4–11 = FILETIME of when it was disabled. A missing value means enabled.
/// </summary>
public readonly record struct StartupApprovedValue(bool IsEnabled, DateTime? DisabledAtUtc)
{
    private const int ValueLength = 12;
    private const int FileTimeOffset = 4;
    private const byte EnabledMarker = 0x02;
    private const byte DisabledMarker = 0x03;
    private const byte DisabledBit = 0x01;

    public static StartupApprovedValue Enabled { get; } = new(true, null);

    public static StartupApprovedValue Disabled(DateTime disabledAtUtc) => new(false, disabledAtUtc);

    /// <summary>Interprets raw registry data; null or empty data means the entry is enabled.</summary>
    public static StartupApprovedValue Parse(byte[]? data)
    {
        if (data is null || data.Length == 0)
        {
            return Enabled;
        }

        var isEnabled = (data[0] & DisabledBit) == 0;
        return new StartupApprovedValue(isEnabled, isEnabled ? null : ReadFileTime(data));
    }

    /// <summary>Encodes the value exactly like Task Manager does.</summary>
    public byte[] ToBytes()
    {
        var bytes = new byte[ValueLength];
        bytes[0] = IsEnabled ? EnabledMarker : DisabledMarker;
        if (!IsEnabled && DisabledAtUtc is { } disabledAt)
        {
            BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(FileTimeOffset), disabledAt.ToFileTimeUtc());
        }

        return bytes;
    }

    private static DateTime? ReadFileTime(byte[] data)
    {
        if (data.Length < ValueLength)
        {
            return null;
        }

        var fileTime = BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(FileTimeOffset));
        return fileTime > 0 ? DateTime.FromFileTimeUtc(fileTime) : null;
    }
}
