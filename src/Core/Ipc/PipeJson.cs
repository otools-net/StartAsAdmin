using System.Text.Json;
using System.Text.Json.Serialization;

namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>JSON settings shared by the pipe protocol and the JSON stores.</summary>
public static class PipeJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions(writeIndented: false);

    /// <summary>Same as <see cref="Options"/> but indented, for files people may open.</summary>
    public static JsonSerializerOptions IndentedOptions { get; } = CreateOptions(writeIndented: true);

    private static JsonSerializerOptions CreateOptions(bool writeIndented) => new(JsonSerializerDefaults.Web)
    {
        WriteIndented = writeIndented,
        Converters = { new JsonStringEnumConverter() },
    };
}
