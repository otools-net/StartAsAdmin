namespace Otools.Net.StartAsAdmin.Core.Dashboard;

/// <summary>One bar of a dashboard chart.</summary>
/// <param name="Label">Text next to the bar (app name or boot date).</param>
/// <param name="Value">Measured duration.</param>
/// <param name="RelativeSize">Size from 0 to 1 relative to the largest bar.</param>
/// <param name="Succeeded">False when the launch failed.</param>
/// <param name="Error">Failure reason, if any.</param>
public sealed record TimingBar(string Label, TimeSpan Value, double RelativeSize, bool Succeeded, string? Error)
{
    /// <summary>Duration formatted for people, e.g. "850 ms", "4.2 s", "1 min 5 s".</summary>
    public string ValueText => DurationFormatter.Format(Value);
}
