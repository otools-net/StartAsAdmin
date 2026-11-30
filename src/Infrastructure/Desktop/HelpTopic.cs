namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>One page of the user guide.</summary>
/// <param name="Id">File name without extension, e.g. "02-first-run-wizard".</param>
/// <param name="Title">First Markdown heading of the page.</param>
/// <param name="FilePath">Full path of the Markdown file.</param>
public sealed record HelpTopic(string Id, string Title, string FilePath);
