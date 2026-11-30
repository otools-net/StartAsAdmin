namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>
/// A file a task runs, as it was when an administrator allowed the task from an unsafe location.
/// </summary>
/// <param name="Path">Full path of the program, or of a script or library named in the arguments.</param>
/// <param name="Sha256">Upper-case hex SHA-256 of the file contents.</param>
/// <param name="Signer">
/// Subject of the valid Authenticode signature, when the file had one. Lets a program update itself: a new
/// version still matches if it is validly signed by the same publisher under the same original file name.
/// </param>
/// <param name="OriginalFileName">The signed original file name (version resource); set together with <paramref name="Signer"/>.</param>
public sealed record FilePin(string Path, string Sha256, string? Signer = null, string? OriginalFileName = null)
{
    /// <summary>
    /// True for the very same bytes, or for a validly signed file from the same publisher with the same signed
    /// original file name. The file name matters: without it any program of that publisher (for Microsoft,
    /// cmd.exe or powershell.exe) could be swapped in. An older signed version still matches (downgrade).
    /// </summary>
    public bool Accepts(string sha256, string? signer, string? originalFileName) =>
        string.Equals(sha256, Sha256, StringComparison.OrdinalIgnoreCase)
        || (Signer is not null
            && !string.IsNullOrWhiteSpace(OriginalFileName)
            && string.Equals(signer, Signer, StringComparison.Ordinal)
            && string.Equals(originalFileName, OriginalFileName, StringComparison.OrdinalIgnoreCase));
}
