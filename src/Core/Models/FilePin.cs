namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>A file a task runs, with the SHA-256 it had when an administrator allowed it from an unsafe location.</summary>
/// <param name="Path">Full path of the program, or of a script or library named in the arguments.</param>
/// <param name="Sha256">Upper-case hex SHA-256 of the file contents.</param>
public sealed record FilePin(string Path, string Sha256);
