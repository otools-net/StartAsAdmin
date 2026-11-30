using System.Xml.Linq;

namespace Otools.Net.StartAsAdmin.App.Tests.Localization;

/// <summary>
/// Layout rules that keep translated (longer) texts from being cut off. Auto-sized DataGrid text columns grow
/// with Spanish/Russian texts and push the columns after them out of view at the window's minimum width.
/// </summary>
public sealed class TranslatedLayoutTests
{
    private static readonly XNamespace _presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void StartupEntries_OnlyTheActionButtonsColumnIsAutoSized()
    {
        var page = XDocument.Load(Path.Combine(RepositoryRoot(), @"src\App\Views\Pages\StartupEntriesPage.xaml"));
        var columns = page.Descendants(_presentation + "DataGrid").Single()
            .Element(_presentation + "DataGrid.Columns")!.Elements().ToList();

        var autoColumns = columns.Where(c => (string?)c.Attribute("Width") == "Auto").ToList();

        Assert.Single(autoColumns);
        Assert.Same(columns[^1], autoColumns[0]);
        Assert.DoesNotContain(columns, c => c.Name.LocalName == "DataGridTextColumn" && (string?)c.Attribute("Width") == "Auto");
    }

    [Fact]
    public void Wizard_StepTitlesWrap()
    {
        var window = XDocument.Load(Path.Combine(RepositoryRoot(), @"src\App\Views\Wizards\WizardWindow.xaml"));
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
