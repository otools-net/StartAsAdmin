namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>
/// Reads the Markdown user guide shipped next to the app (docs/user-guide → Help\). English pages are in the
/// folder itself; translations in a sub-folder per language (Help\es\, Help\ru\) with the same file names. A page
/// that is not translated yet is shown in English.
/// </summary>
public sealed class HelpLibrary(string helpFolder, string? language = null)
{
    private const string HeadingPrefix = "# ";

    /// <summary>Topics ordered by file name (files are numbered, e.g. 01-getting-started.md).</summary>
    public IReadOnlyList<HelpTopic> GetTopics()
    {
        if (!Directory.Exists(helpFolder))
        {
            return [];
        }

        return Directory.EnumerateFiles(helpFolder, "*.md")
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(Translated)
            .Select(path => new HelpTopic(Path.GetFileNameWithoutExtension(path), ReadTitle(path), path))
            .ToList();
    }

    public static string ReadContent(HelpTopic topic)
    {
        ArgumentNullException.ThrowIfNull(topic);
        return File.ReadAllText(topic.FilePath);
    }

    /// <summary>Finds a topic by id (or by the part after the number prefix, e.g. "managed-tasks").</summary>
    public HelpTopic? Find(string idOrSlug) =>
        GetTopics().FirstOrDefault(t =>
            string.Equals(t.Id, idOrSlug, StringComparison.OrdinalIgnoreCase)
            || t.Id.EndsWith("-" + idOrSlug, StringComparison.OrdinalIgnoreCase));

    private string Translated(string englishPath)
    {
        if (string.IsNullOrEmpty(language))
        {
            return englishPath;
        }

        var translated = Path.Combine(helpFolder, language, Path.GetFileName(englishPath));
        return File.Exists(translated) ? translated : englishPath;
    }

    private static string ReadTitle(string path)
    {
        var heading = File.ReadLines(path).FirstOrDefault(line => line.StartsWith(HeadingPrefix, StringComparison.Ordinal));
        return heading is null ? Path.GetFileNameWithoutExtension(path) : heading[HeadingPrefix.Length..].Trim();
    }
}
