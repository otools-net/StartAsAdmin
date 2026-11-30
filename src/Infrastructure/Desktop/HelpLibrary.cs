namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Reads the Markdown user guide shipped next to the app (docs/user-guide → Help\).</summary>
public sealed class HelpLibrary(string helpFolder)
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

    private static string ReadTitle(string path)
    {
        var heading = File.ReadLines(path).FirstOrDefault(line => line.StartsWith(HeadingPrefix, StringComparison.Ordinal));
        return heading is null ? Path.GetFileNameWithoutExtension(path) : heading[HeadingPrefix.Length..].Trim();
    }
}
