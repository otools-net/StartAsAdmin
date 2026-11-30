using Otools.Net.StartAsAdmin.App.Resources;

namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>A read-only step with explanatory paragraphs.</summary>
public sealed class InfoStepViewModel(string title, string description, IReadOnlyList<string> paragraphs) : WizardStepViewModel
{
    public override string Title { get; } = title;

    public override string Description { get; } = description;

    public IReadOnlyList<string> Paragraphs { get; } = paragraphs;

    public static InfoStepViewModel HowItWorks() => new(
        Strings.FirstRun_HowTitle,
        Strings.FirstRun_HowDescription,
        [Strings.FirstRun_How1, Strings.FirstRun_How2, Strings.FirstRun_How3, Strings.FirstRun_How4, Strings.FirstRun_HowSafety]);

    public static InfoStepViewModel Done() => new(
        Strings.FirstRun_DoneTitle,
        Strings.FirstRun_DoneDescription,
        [Strings.FirstRun_Done1, Strings.FirstRun_Done2, Strings.FirstRun_Done3, Strings.FirstRun_Done4]);
}
