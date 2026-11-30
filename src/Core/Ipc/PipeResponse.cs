using System.Text.Json;
using Otools.Net.StartAsAdmin.Core.Resources;

namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>The service's answer to a <see cref="PipeRequest"/>.</summary>
public sealed record PipeResponse(bool Success, string? Error = null, JsonElement? Payload = null)
{
    public static PipeResponse Ok() => new(true);

    public static PipeResponse Ok<T>(T payload) =>
        new(true, null, JsonSerializer.SerializeToElement(payload, PipeJson.Options));

    public static PipeResponse Fail(string error) => new(false, error);

    /// <summary>Returns the payload, or throws <see cref="PipeCommandException"/> when the call failed.</summary>
    public T GetPayload<T>()
    {
        EnsureSuccess();
        return Payload is { } element
            ? element.Deserialize<T>(PipeJson.Options) ?? throw new InvalidDataException("Response payload is empty.")
            : throw new InvalidDataException("Response has no payload.");
    }

    public void EnsureSuccess()
    {
        if (!Success)
        {
            throw new PipeCommandException(Error ?? CoreStrings.Pipe_UnknownError);
        }
    }
}
