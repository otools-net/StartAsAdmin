using System.Text;

namespace Otools.Net.StartAsAdmin.Core.Parsing;

/// <summary>
/// Builds a Windows command line from separate arguments, so that the started program (CommandLineToArgvW /
/// the C runtime rules that .NET uses for <c>args</c>) gets back exactly the same arguments, whatever they contain.
/// </summary>
public static class CommandLineQuoting
{
    private const char Quote = '"';
    private const char Backslash = '\\';

    /// <summary>Joins the arguments, quoting each one only when needed.</summary>
    public static string Join(IEnumerable<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return string.Join(' ', arguments.Select(QuoteArgument));
    }

    /// <summary>Quotes one argument: backslashes are doubled only where they precede a quote.</summary>
    public static string QuoteArgument(string argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        if (argument.Length > 0 && !argument.Any(c => char.IsWhiteSpace(c) || c == Quote))
        {
            return argument;
        }

        var builder = new StringBuilder(argument.Length + 2).Append(Quote);
        var backslashes = 0;
        foreach (var character in argument)
        {
            if (character == Backslash)
            {
                backslashes++;
                continue;
            }

            // Backslashes before a quote must be doubled, and the quote itself escaped.
            var count = character == Quote ? (backslashes * 2) + 1 : backslashes;
            builder.Append(Backslash, count).Append(character);
            backslashes = 0;
        }

        // Trailing backslashes are followed by the closing quote, so they are doubled too.
        return builder.Append(Backslash, backslashes * 2).Append(Quote).ToString();
    }
}
