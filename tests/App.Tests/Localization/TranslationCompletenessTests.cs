using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Tests.Localization;

/// <summary>
/// Every UI text exists in every language with the same placeholders, plural texts have the number of forms the
/// language needs (<see cref="PluralText"/>), and no literal text is left in the XAML.
/// </summary>
public sealed partial class TranslationCompletenessTests
{
    public static TheoryData<string, string> ResourcesAndLanguages()
    {
        var data = new TheoryData<string, string>();
        foreach (var resource in Resources.Keys)
        {
            foreach (var language in UiLanguages.All.Where(l => l != UiLanguages.English))
            {
                data.Add(resource, language);
            }
        }

        return data;
    }

    private static readonly Dictionary<string, ResourceManager> Resources = new()
    {
        ["App"] = Strings.ResourceManager,
        ["Core"] = new("Otools.Net.StartAsAdmin.Core.Resources.CoreStrings", typeof(ManagedTask).Assembly),
        ["Infrastructure"] = new("Otools.Net.StartAsAdmin.Infrastructure.Resources.InfrastructureStrings", typeof(AppSettings).Assembly),
    };

    [Theory]
    [MemberData(nameof(ResourcesAndLanguages))]
    public void Translation_HasExactlyTheEnglishKeys(string resource, string language)
    {
        var english = Read(resource, CultureInfo.InvariantCulture);
        var translated = Read(resource, CultureInfo.GetCultureInfo(language));

        Assert.Empty(english.Keys.Except(translated.Keys));
        Assert.Empty(translated.Keys.Except(english.Keys));
        Assert.All(translated, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value), entry.Key));
    }

    [Theory]
    [MemberData(nameof(ResourcesAndLanguages))]
    public void Translation_KeepsPlaceholdersAndPluralForms(string resource, string language)
    {
        var english = Read(resource, CultureInfo.InvariantCulture);
        var translated = Read(resource, CultureInfo.GetCultureInfo(language));
        var formsNeeded = language == UiLanguages.Russian ? 3 : 2;

        foreach (var (key, englishText) in english)
        {
            var text = translated[key];
            var isPlural = englishText.Contains(PluralText.Separator, StringComparison.Ordinal);
            var forms = text.Split(PluralText.Separator);
            Assert.True(!isPlural || forms.Length == formsNeeded, $"{key} needs {formsNeeded} plural forms in '{language}'");
            Assert.True(isPlural || forms.Length == 1, $"{key} is not a plural text in English");

            // A plural form may leave the count out ("Turn the original entry back on"), so compare across all forms.
            var englishPlaceholders = Placeholders(englishText);
            Assert.True(englishPlaceholders.SetEquals(Placeholders(text)), $"{key} ({language}) uses other placeholders than the English text");
            Assert.All(forms, form => Assert.Subset(englishPlaceholders, Placeholders(form)));
        }
    }

    [Fact]
    public void Xaml_HasNoLiteralUserText()
    {
        var views = Path.Combine(RepositoryRoot(), "src", "App", "Views");
        var files = Directory.EnumerateFiles(views, "*.xaml", SearchOption.AllDirectories)
            .Select(file => (Name: Path.GetFileName(file), Xaml: XmlComment().Replace(File.ReadAllText(file), string.Empty)))
            .ToList();
        var attributes = files
            .SelectMany(file => LiteralTextAttribute().Matches(file.Xaml).Select(m => $"{file.Name}: {m.Value}"))
            .Where(found => !AllowedLiterals.Any(allowed => found.EndsWith($"\"{allowed}\"", StringComparison.Ordinal)));
        var elementText = files
            .SelectMany(file => ElementText().Matches(file.Xaml).Select(m => $"{file.Name}: {m.Groups[1].Value.Trim()}"));

        Assert.Empty(attributes.Concat(elementText));
    }

    public static TheoryData<string> TranslatedLanguages() => new(UiLanguages.All.Where(l => l != UiLanguages.English));

    [Theory]
    [MemberData(nameof(TranslatedLanguages))]
    public void UserGuide_HasEveryPageInEveryLanguage(string language)
    {
        var guide = Path.Combine(RepositoryRoot(), "docs", "user-guide");
        var english = PageNames(guide);
        var translated = PageNames(Path.Combine(guide, language));

        Assert.Equal(english, translated);
        Assert.All(translated, page => Assert.StartsWith("# ", File.ReadAllText(Path.Combine(guide, language, page)), StringComparison.Ordinal));
    }

    public static TheoryData<string> Readmes() =>
        new(UiLanguages.All.Select(l => l == UiLanguages.English ? "README.md" : $"README.{l}.md"));

    /// <summary>README.md is the English default; every language has its own README with the language links.</summary>
    [Theory]
    [MemberData(nameof(Readmes))]
    public void Readme_ExistsPerLanguage_LinksTheOthers_AndHasNoBrokenLocalLinks(string readme)
    {
        var root = RepositoryRoot();
        var text = File.ReadAllText(Path.Combine(root, readme));

        Assert.All(Readmes(), other => Assert.True(
            other.Data == readme || text.Contains($"]({other.Data})", StringComparison.Ordinal), $"{readme} does not link {other.Data}"));
        var broken = LocalLink().Matches(text)
            .Select(m => m.Groups["target"].Value.Split('#')[0])
            .Where(target => target.Length > 0 && !File.Exists(Path.Combine(root, target)) && !Directory.Exists(Path.Combine(root, target)))
            .ToList();
        Assert.Empty(broken);
    }

    /// <summary>Markdown links/images and HTML src/srcset that point into the repository (not http, not #anchors).</summary>
    [GeneratedRegex("""(?:\]\(|src="|srcset=")(?<target>(?!https?:|#)[^)"\s]+)""")]
    private static partial Regex LocalLink();

    private static List<string> PageNames(string folder) =>
        Directory.EnumerateFiles(folder, "*.md").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList()!;

    /// <summary>Brand name, the Windows SYSTEM account and sample input: the same in every language.</summary>
    private static readonly string[] AllowedLiterals = ["StartAsAdmin", "SYSTEM", @".\Admin", "/min"];

    [GeneratedRegex(@"(?<![\w:.])(?:Text|Content|Header|Title|ToolTip|Message|PlaceholderText|Description)=""[^""{][^""]*[A-Za-z][^""]*""")]
    private static partial Regex LiteralTextAttribute();

    /// <summary>Text between tags, e.g. <c>&lt;TextBlock&gt;Some words&lt;/TextBlock&gt;</c>.</summary>
    [GeneratedRegex(@">([^<]*[A-Za-z][^<]*)<")]
    private static partial Regex ElementText();

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex XmlComment();

    [GeneratedRegex(@"\{\d+(?:[:,][^}]*)?\}")]
    private static partial Regex Placeholder();

    private static HashSet<string> Placeholders(string text) =>
        Placeholder().Matches(text).Select(m => m.Value).ToHashSet(StringComparer.Ordinal);

    private static Dictionary<string, string> Read(string resource, CultureInfo culture)
    {
        var set = Resources[resource].GetResourceSet(culture, createIfNotExists: true, tryParents: false)
            ?? throw new InvalidOperationException($"No '{culture.Name}' resources for {resource}.");
        return set.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!, StringComparer.Ordinal);
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Otools.Net.StartAsAdmin.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
