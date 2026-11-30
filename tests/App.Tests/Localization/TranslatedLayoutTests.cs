using System.Xml.Linq;

namespace Otools.Net.StartAsAdmin.App.Tests.Localization;

/// <summary>
/// Layout rules that keep translated (longer) texts from being cut off. Auto-sized DataGrid text columns grow
/// with Spanish/Russian texts and push the columns after them out of view at the window's minimum width.
/// </summary>
public sealed class TranslatedLayoutTests
{
    private static readonly XNamespace _presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>
    /// No column is Auto-sized: Auto text columns grow with translations, and an Auto action-buttons column only
    /// grows after the rows load (the star columns already took the width) and spills past the grid's right edge.
    /// The action buttons sit in the last column, with a fixed pixel width.
    /// </summary>
    [Fact]
    public void StartupEntries_NoColumnIsAutoSizedAndTheActionButtonsColumnHasAFixedWidth()
    {
        var page = XDocument.Load(Path.Combine(RepositoryRoot(), "src", "App", "Views", "Pages", "StartupEntriesPage.xaml"));
        var columns = page.Descendants(_presentation + "DataGrid").Single()
            .Element(_presentation + "DataGrid.Columns")!.Elements().ToList();

        Assert.DoesNotContain(columns, c => (string?)c.Attribute("Width") == "Auto");

        var actions = columns[^1];
        Assert.Contains(actions.Descendants(), e => e.Name.LocalName == "Button");
        Assert.True(double.TryParse((string?)actions.Attribute("Width"), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var width) && width > 0,
            "The action buttons column needs a fixed pixel width.");
    }

    [Fact]
    public void Wizard_StepTitlesWrap()
    {
        var window = XDocument.Load(Path.Combine(RepositoryRoot(), "src", "App", "Views", "Wizards", "WizardWindow.xaml"));
        var title = window.Descendants(_presentation + "TextBlock")
            .Single(e => (string?)e.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Name") == "StepTitle");

        Assert.Equal("Wrap", (string?)title.Attribute("TextWrapping"));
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
