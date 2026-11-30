using System.Security.Cryptography;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Security;

namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>
/// SHA-256 pins for tasks an administrator allowed from an unsafe location (<see cref="ManagedTask.AllowUntrustedLocation"/>).
/// Without them a standard user could replace the allowed program after the fact and get admin rights.
/// </summary>
internal static class FilePinning
{
    /// <summary>The program, plus code files in the arguments (any existing file for a script host).</summary>
    public static IReadOnlyList<string> PinnedPaths(ManagedTask task)
    {
        var paths = new List<string> { task.ExecutablePath };
        var isScriptHost = ProgramKinds.IsScriptHost(task.ExecutablePath);
        paths.AddRange(CommandLineReferences.Parse(task.Arguments).LocalPaths
            .Where(path => (isScriptHost || ProgramKinds.IsCodeFile(path)) && File.Exists(path)));
        return paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Hash of every file, plus the signer when the file carries a valid Authenticode signature.</summary>
    public static IReadOnlyList<FilePin> Pin(ManagedTask task) =>
        PinnedPaths(task).Select(path =>
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var signer = AuthenticodeSigner.TryGet(stream);
            return new FilePin(path, Hash(stream), signer?.Subject, signer?.OriginalFileName);
        }).ToList();

    /// <summary>
    /// Opens each pinned file with read-only sharing (no write, no delete: the file cannot be replaced or
    /// renamed, and neither can its folder), hashes it through that handle, and keeps the handles open.
    /// </summary>
    public static PinCheck Verify(ManagedTask task)
    {
        if (task.Pins is not { Count: > 0 } pins)
        {
            return PinCheck.Blocked("This task was allowed from an unsafe location before StartAsAdmin pinned its files. "
                + "Open it in the task wizard and save it again to confirm the program.");
        }

        var held = new List<IDisposable>();
        try
        {
            var reason = CheckEach(pins, held) ?? CheckNothingNewToPin(task, pins);
            if (reason is null)
            {
                return new PinCheck(null, held);
            }

            DisposeAll(held);
            return PinCheck.Blocked(reason);
        }
        catch
        {
            DisposeAll(held);
            throw;
        }
    }

    private static string? CheckEach(IReadOnlyList<FilePin> pins, List<IDisposable> held)
    {
        foreach (var pin in pins)
        {
            FileStream stream;
            try
            {
                stream = new FileStream(pin.Path, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return $"'{pin.Path}' cannot be opened to check it ({ex.Message}).";
            }

            held.Add(stream);
            if (!Matches(pin, stream))
            {
                return $"'{pin.Path}' changed since an administrator allowed it. If you updated the program yourself, "
                    + "open the task in the wizard and save it again.";
            }
        }

        return null;
    }

    /// <summary>A script that appeared in the arguments after pinning (it did not exist then) is not covered.</summary>
    private static string? CheckNothingNewToPin(ManagedTask task, IReadOnlyList<FilePin> pins)
    {
        var unpinned = PinnedPaths(task).FirstOrDefault(path =>
            !pins.Any(pin => string.Equals(pin.Path, path, StringComparison.OrdinalIgnoreCase)));
        return unpinned is null ? null : $"'{unpinned}' was not there when an administrator allowed this task.";
    }

    /// <summary>Same bytes; or, for a signed pin, a valid signature of the same publisher and file (an update).</summary>
    private static bool Matches(FilePin pin, FileStream stream)
    {
        var hash = Hash(stream);
        var sameBytes = pin.Accepts(hash, signer: null, originalFileName: null);
        if (sameBytes || pin.Signer is null)
        {
            return sameBytes;
        }

        var signer = AuthenticodeSigner.TryGet(stream); // only for a changed, signed-pinned file
        return pin.Accepts(hash, signer?.Subject, signer?.OriginalFileName);
    }

    private static string Hash(Stream stream)
    {
        stream.Position = 0;
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void DisposeAll(List<IDisposable> held)
    {
        foreach (var item in held)
        {
            item.Dispose();
        }
    }
}
