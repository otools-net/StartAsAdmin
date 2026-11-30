using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Otools.Net.StartAsAdmin.App.Views.Behaviors;

/// <summary>Vertical scroll position of one <see cref="ScrollViewer"/>, for <see cref="MouseWheelScrollRouter.SelectTarget"/>.</summary>
/// <param name="Offset">Current vertical offset.</param>
/// <param name="ScrollableHeight">Maximum vertical offset (0 when the content fits).</param>
public readonly record struct ScrollState(double Offset, double ScrollableHeight)
{
    private const double Tolerance = 0.5;

    /// <summary>True when a wheel turn with this <paramref name="delta"/> (positive = up) would move the content.</summary>
    public bool CanScroll(int delta) =>
        ScrollableHeight > Tolerance && (delta > 0 ? Offset > Tolerance : Offset < ScrollableHeight - Tolerance);
}

/// <summary>
/// Makes the mouse wheel scroll the innermost area under the mouse that can still move. Without it, WPF's
/// ScrollViewer marks every wheel event as handled even when it is already at the end, so a list or grid
/// inside a scrolling page "eats" the wheel; and text in the help viewer did not scroll at all.
/// </summary>
public static class MouseWheelScrollRouter
{
    /// <summary>Registers the handler for every window of the application. Call once at start-up.</summary>
    public static void Register() =>
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnPreviewMouseWheel));

    /// <summary>
    /// Chooses which scroll viewer of the chain (innermost first) should receive the wheel: the innermost
    /// one that can still move in that direction. Returns null when nothing can scroll.
    /// </summary>
    public static int? SelectTarget(IReadOnlyList<ScrollState> chain, int delta)
    {
        ArgumentNullException.ThrowIfNull(chain);
        if (delta == 0)
        {
            return null;
        }

        for (var i = 0; i < chain.Count; i++)
        {
            if (chain[i].CanScroll(delta))
            {
                return i;
            }
        }

        return null;
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var viewers = FindScrollViewers(e.OriginalSource as DependencyObject);
        var index = SelectTarget(viewers.ConvertAll(v => new ScrollState(v.VerticalOffset, v.ScrollableHeight)), e.Delta);
        if (index is not { } target)
        {
            return;
        }

        // Same distance as a native wheel turn: "lines per notch" from the Windows mouse settings.
        var notches = Math.Max(1, Math.Abs(e.Delta) / Mouse.MouseWheelDeltaForOneLine);
        var lines = notches * Math.Max(1, SystemParameters.WheelScrollLines);
        for (var i = 0; i < lines; i++)
        {
            if (e.Delta > 0)
            {
                viewers[target].LineUp();
            }
            else
            {
                viewers[target].LineDown();
            }
        }

        e.Handled = true;
    }

    /// <summary>Scroll viewers from the element under the mouse up to the window, innermost first.</summary>
    private static List<ScrollViewer> FindScrollViewers(DependencyObject? start)
    {
        var result = new List<ScrollViewer>();
        for (var node = start; node is not null; node = GetParent(node))
        {
            if (node is ScrollViewer viewer)
            {
                result.Add(viewer);
            }
            else if (node is FlowDocumentScrollViewer document
                && document.Template?.FindName("PART_ContentHost", document) is ScrollViewer inner
                && !result.Contains(inner))
            {
                // Text in a FlowDocument reaches its viewer through the logical tree, skipping the inner ScrollViewer.
                result.Add(inner);
            }
        }

        return result;
    }

    private static DependencyObject? GetParent(DependencyObject node) =>
        node is Visual or Visual3D ? VisualTreeHelper.GetParent(node) ?? LogicalTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
}
