using System.Buffers.Binary;
using System.Text.Json;

namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>
/// Message framing for the named pipe: a 4-byte little-endian length followed by UTF-8 JSON.
/// </summary>
public static class PipeProtocol
{
    /// <summary>Name of the pipe the service listens on.</summary>
    public const string PipeName = "Otools.Net.StartAsAdmin";

    /// <summary>Upper bound for one message, so a bad client cannot make the service allocate gigabytes.</summary>
    public const int MaxMessageBytes = 4 * 1024 * 1024;

    private const int HeaderBytes = sizeof(int);

    public static async Task WriteAsync<T>(Stream stream, T message, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message, PipeJson.Options);
        if (body.Length > MaxMessageBytes)
        {
            throw new InvalidDataException($"Message of {body.Length} bytes exceeds the {MaxMessageBytes} byte limit.");
        }

        var header = new byte[HeaderBytes];
        BinaryPrimitives.WriteInt32LittleEndian(header, body.Length);
        await stream.WriteAsync(header, cancellationToken).ConfigureAwait(false);
        await stream.WriteAsync(body, cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    public static async Task<T> ReadAsync<T>(Stream stream, CancellationToken cancellationToken)
    {
        var header = new byte[HeaderBytes];
        await stream.ReadExactlyAsync(header, cancellationToken).ConfigureAwait(false);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is <= 0 or > MaxMessageBytes)
        {
            throw new InvalidDataException($"Invalid message length {length}.");
        }

        var body = new byte[length];
        await stream.ReadExactlyAsync(body, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize<T>(body, PipeJson.Options)
            ?? throw new InvalidDataException("Received an empty message.");
    }
}
