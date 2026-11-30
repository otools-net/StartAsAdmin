using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Browses the Markdown user guide shipped with the app.</summary>
public sealed partial class HelpViewModel(HelpLibrary library) : ObservableObject
{
    [ObservableProperty]
    private HelpTopic? _selectedTopic;

    [ObservableProperty]
    private string _content = string.Empty;

    public ObservableCollection<HelpTopic> Topics { get; } = [];

    public void Load()
    {
        if (Topics.Count > 0)
        {
            return;
        }

        foreach (var topic in library.GetTopics())
        {
            Topics.Add(topic);
        }

        SelectedTopic ??= Topics.FirstOrDefault();
    }

    /// <summary>Opens a topic by id or slug (e.g. "managed-tasks"); used by the "?" buttons on pages.</summary>
    public bool Show(string idOrSlug)
    {
        Load();
        var topic = library.Find(idOrSlug);
        if (topic is null)
        {
            return false;
        }

        SelectedTopic = Topics.FirstOrDefault(t => t.Id == topic.Id) ?? topic;
        return true;
    }

    partial void OnSelectedTopicChanged(HelpTopic? value) =>
        Content = value is null
            ? Strings.Help_GuideNotFound
            : HelpLibrary.ReadContent(value);
}
