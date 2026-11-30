namespace Otools.Net.StartAsAdmin.Core.Parsing;

/// <summary>Splits a startup command line (as stored in Run keys) into executable path and arguments.</summary>
public static class CommandLineSplitter
{
    private const char Quote = '"';
    private const string ExeExtension = ".exe";

    /// <summary>
    /// Splits <paramref name="commandLine"/>. Handles quoted paths, and unquoted paths with spaces
    /// such as <c>C:\Program Files\Hardware Monitor\Monitor.exe /min</c>. Environment variables are expanded.
    /// </summary>
    public static (string ExecutablePath, string Arguments) Split(string commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        var trimmed = Environment.ExpandEnvironmentVariables(commandLine.Trim());
        if (trimmed.Length == 0)
        {
            return (string.Empty, string.Empty);
        }

        return trimmed[0] == Quote ? SplitQuoted(trimmed) : SplitUnquoted(trimmed);
    }

    private static (string, string) SplitQuoted(string commandLine)
    {
        var closingQuote = commandLine.IndexOf(Quote, 1);
        if (closingQuote < 0)
        {
            return (commandLine.Trim(Quote), string.Empty);
        }

        var path = commandLine[1..closingQuote];
        var arguments = commandLine[(closingQuote + 1)..].Trim();
        return (path, arguments);
    }

    private static (string, string) SplitUnquoted(string commandLine)
    {
        var exeEnd = FindExeExtensionEnd(commandLine);
        if (exeEnd > 0)
        {
            return (commandLine[..exeEnd], commandLine[exeEnd..].Trim());
        }

        var firstSpace = commandLine.IndexOf(' ', StringComparison.Ordinal);
        return firstSpace < 0
            ? (commandLine, string.Empty)
            : (commandLine[..firstSpace], commandLine[(firstSpace + 1)..].Trim());
    }

    /// <summary>Index just after the first ".exe" that ends a token, or -1.</summary>
    private static int FindExeExtensionEnd(string commandLine)
    {
        var searchFrom = 0;
        while (searchFrom < commandLine.Length)
        {
            var index = commandLine.IndexOf(ExeExtension, searchFrom, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return -1;
            }

            var end = index + ExeExtension.Length;
            if (end == commandLine.Length || commandLine[end] == ' ')
            {
                return end;
            }

            searchFrom = end;
        }

        return -1;
    }
}
