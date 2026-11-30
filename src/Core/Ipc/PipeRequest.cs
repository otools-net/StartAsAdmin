using System.Text.Json;

namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>A request sent by the app to the service.</summary>
public sealed record PipeRequest(PipeCommand Command, JsonElement? Payload = null)
{
    /// <summary>
    /// UI language of the app (e.g. "es"), so messages the service returns (validation errors, safety-check reasons)
    /// match the app. Only a supported language is honoured (<see cref="Localization.UiLanguages.Find"/>); logs stay English.
    /// </summary>
    public string? Language { get; init; }

    public static PipeRequest Create<T>(PipeCommand command, T payload) =>
        new(command, JsonSerializer.SerializeToElement(payload, PipeJson.Options));

    /// <summary>Deserializes the payload; throws <see cref="InvalidDataException"/> when it is missing.</summary>
    public T GetPayload<T>() =>
        Payload is { } element
            ? element.Deserialize<T>(PipeJson.Options) ?? throw new InvalidDataException($"Payload for {Command} is empty.")
            : throw new InvalidDataException($"Command {Command} requires a payload.");
}
