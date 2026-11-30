using System.Text.RegularExpressions;

namespace Otools.Net.StartAsAdmin.Core.Security;

/// <summary>
/// What a task's arguments point at. A trusted program such as <c>cmd.exe</c> is only as safe as the
/// script it is told to run, so the files named in the arguments need the same check as the program.
/// </summary>
/// <param name="LocalPaths">Absolute local paths (<c>C:\…</c>), as written.</param>
/// <param name="NetworkPaths">UNC paths (<c>\\server\share\…</c>): their permissions cannot be checked.</param>
/// <param name="Urls">http(s) addresses.</param>
public sealed partial record CommandLineReferences(
    IReadOnlyList<string> LocalPaths,
    IReadOnlyList<string> NetworkPaths,
    IReadOnlyList<string> Urls)
{
    private const char Quote = '"';
    private const string UncPrefix = @"\\";
    private const string DevicePrefix = @"\\.\";
    private const string LongPathPrefix = @"\\?\";

    /// <summary>Characters around a path that are not part of it (quotes, a trailing comma before a DLL entry point).</summary>
    private static readonly char[] _trimmed = [Quote, '\'', ',', ';', ')', '(', ' '];

    /// <summary>
    /// Finds the paths and addresses in <paramref name="arguments"/>. A path may follow a switch
    /// (<c>/log:C:\x</c>, <c>-File=C:\x</c>) or be followed by a DLL entry point (<c>C:\x.dll,Main</c>).
    /// Relative paths are not returned: they resolve against the working directory, which is checked itself.
    /// </summary>
    public static CommandLineReferences Parse(string? arguments)
    {
        var local = new List<string>();
        var network = new List<string>();
        var urls = new List<string>();
        foreach (var token in Tokenize(arguments ?? string.Empty))
        {
            Classify(token, local, network, urls);
        }

        return new CommandLineReferences(local, network, urls);
    }

    private static void Classify(string token, List<string> local, List<string> network, List<string> urls)
    {
        if (UrlPattern().Match(token) is { Success: true } url)
        {
            urls.Add(token[url.Index..].TrimEnd(_trimmed));
            return;
        }

        var unc = token.IndexOf(UncPrefix, StringComparison.Ordinal);
        if (unc >= 0 && !IsDeviceOrLongPath(token, unc))
        {
            network.Add(Clean(token[unc..]));
            return;
        }

        var drive = DrivePathPattern().Match(token);
        if (drive.Success)
        {
            local.Add(Clean(token[drive.Index..]));
        }
    }

    private static bool IsDeviceOrLongPath(string token, int index) =>
        string.CompareOrdinal(token, index, DevicePrefix, 0, DevicePrefix.Length) == 0
        || string.CompareOrdinal(token, index, LongPathPrefix, 0, LongPathPrefix.Length) == 0;

    /// <summary>Drops a DLL entry point (<c>,Main</c>) and the quotes or brackets around the path.</summary>
    private static string Clean(string path)
    {
        var comma = path.IndexOf(',', StringComparison.Ordinal);
        var withoutEntryPoint = comma > 0 ? path[..comma] : path;
        return withoutEntryPoint.Trim(_trimmed);
    }

    /// <summary>Splits on spaces outside double quotes; quotes are kept out of the tokens.</summary>
    private static IEnumerable<string> Tokenize(string arguments)
    {
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        foreach (var character in arguments)
        {
            if (character == Quote)
            {
                inQuotes = !inQuotes;
            }
            else if (char.IsWhiteSpace(character) && !inQuotes)
            {
                if (current.Length > 0)
                {
                    yield return current.ToString();
                    current.Clear();
                }
            }
            else
            {
                current.Append(character);
            }
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }

    /// <summary>A drive letter not preceded by another letter (so <c>http://</c> is not read as drive P).</summary>
    [GeneratedRegex(@"(?<![A-Za-z])[A-Za-z]:[\\/]", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex DrivePathPattern();

    [GeneratedRegex(@"https?://", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex UrlPattern();
}
