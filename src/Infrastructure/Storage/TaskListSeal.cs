using System.Security.Cryptography;
using System.Text.Json;

namespace Otools.Net.StartAsAdmin.Infrastructure.Storage;

/// <summary>
/// SHA-256 of the task list, kept in the SYSTEM-only <c>secure</c> folder. Defence in depth behind the folder
/// ACL (ADR-004): if a standard user ever manages to write <c>tasks.json</c>, they still cannot update this
/// seal, so the change is detected. A plain hash is enough because the seal lives where only SYSTEM can write.
/// The write is two-phase (<see cref="BeginWrite"/> then <see cref="CompleteWrite"/>) so a crash between
/// writing the seal and the list never makes the service reject its own list.
/// </summary>
public sealed class TaskListSeal(string sealPath)
{
    public bool IsPresent => File.Exists(sealPath);

    /// <summary>True when <paramref name="content"/> is the sealed list (or the one being written). False without a seal.</summary>
    public bool Matches(byte[] content)
    {
        if (Read() is not { } state)
        {
            return false;
        }

        var hash = Hash(content);
        return string.Equals(hash, state.Current, StringComparison.Ordinal)
            || string.Equals(hash, state.Pending, StringComparison.Ordinal);
    }

    /// <summary>Call before replacing the list: both the old and the new content are accepted until <see cref="CompleteWrite"/>.</summary>
    public void BeginWrite(byte[] newContent) => Write(new SealState(Read()?.Current, Hash(newContent)));

    /// <summary>Call after the list was written: only <paramref name="content"/> is accepted from now on.</summary>
    public void CompleteWrite(byte[] content) => Write(new SealState(Hash(content), null));

    /// <summary>Removes the seal (after the list was quarantined); the next list written is sealed anew.</summary>
    public void Clear()
    {
        if (IsPresent)
        {
            File.Delete(sealPath);
        }
    }

    private SealState? Read()
    {
        if (!IsPresent)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<SealState>(File.ReadAllText(sealPath));
        }
        catch (JsonException)
        {
            return new SealState(null, null); // unreadable seal matches nothing
        }
    }

    private void Write(SealState state) => AtomicFile.WriteAllText(sealPath, JsonSerializer.Serialize(state));

    private static string Hash(byte[] content) => Convert.ToHexString(SHA256.HashData(content));

    private sealed record SealState(string? Current, string? Pending);
}
