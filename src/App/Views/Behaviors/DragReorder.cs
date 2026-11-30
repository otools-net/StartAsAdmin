using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Otools.Net.StartAsAdmin.App.ViewModels;

namespace Otools.Net.StartAsAdmin.App.Views.Behaviors;

/// <summary>
/// Lets the user reorder the items of an <see cref="ItemsControl"/> by dragging them. Set
/// <c>DragReorder.Command</c> on the control; on drop it runs with an <see cref="ItemMove"/>. Dragging starts
/// anywhere on an item except on buttons, toggles and text boxes, and only while the command can execute.
/// A line shows where the item will land, and the surrounding scroll viewer scrolls near its edges.
/// </summary>
public static class DragReorder
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command", typeof(ICommand), typeof(DragReorder), new PropertyMetadata(null, OnCommandChanged));

    private static readonly DependencyProperty StateProperty = DependencyProperty.RegisterAttached(
        "State", typeof(DragState), typeof(DragReorder));

    private const string DataFormat = "Otools.Net.StartAsAdmin.DragReorderItem";
    private const double AutoScrollMargin = 40;

    public static ICommand? GetCommand(DependencyObject element) => (ICommand?)element.GetValue(CommandProperty);

    public static void SetCommand(DependencyObject element, ICommand? value) => element.SetValue(CommandProperty, value);

    /// <summary>
    /// Index the item gets after the move. <paramref name="insertBefore"/> is the position of the drop line
    /// (0 = before the first item, count = after the last), counted with the dragged item still in the list.
    /// </summary>
    public static int GetNewIndex(int sourceIndex, int insertBefore) =>
        insertBefore > sourceIndex ? insertBefore - 1 : insertBefore;

    /// <summary>
    /// Position of the drop line for a pointer at <paramref name="y"/>: before the first item whose vertical
    /// middle is below the pointer, or after the last item.
    /// </summary>
    public static int GetInsertionIndex(IReadOnlyList<double> itemMiddles, double y)
    {
        ArgumentNullException.ThrowIfNull(itemMiddles);
        for (var i = 0; i < itemMiddles.Count; i++)
        {
            if (y < itemMiddles[i])
            {
                return i;
            }
        }

        return itemMiddles.Count;
    }

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ItemsControl list)
        {
            return;
        }

        list.PreviewMouseLeftButtonDown -= OnPreviewMouseDown;
        list.PreviewMouseMove -= OnPreviewMouseMove;
        list.DragOver -= OnDragOver;
        list.DragLeave -= OnDragLeave;
        list.Drop -= OnDrop;
        if (e.NewValue is null)
        {
            list.AllowDrop = false;
            return;
        }

        list.AllowDrop = true;
        if (list.Background is null)
        {
            // Without a background the gaps between items are not hit-testable and the drop line would flicker.
            list.Background = Brushes.Transparent;
        }

        list.PreviewMouseLeftButtonDown += OnPreviewMouseDown;
        list.PreviewMouseMove += OnPreviewMouseMove;
        list.DragOver += OnDragOver;
        list.DragLeave += OnDragLeave;
        list.Drop += OnDrop;
    }

    private static void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        var list = (ItemsControl)sender;
        list.ClearValue(StateProperty);
        if (e.OriginalSource is not DependencyObject source || IsInteractive(source, list)
            || GetCommand(list) is not { } command || !command.CanExecute(null))
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(list, source) is FrameworkElement container)
        {
            list.SetValue(StateProperty, new DragState(container, e.GetPosition(list)));
        }
    }

    private static void OnPreviewMouseMove(object sender, MouseEventArgs e)
    {
        var list = (ItemsControl)sender;
        if (list.GetValue(StateProperty) is not DragState state)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            list.ClearValue(StateProperty);
            return;
        }

        var offset = e.GetPosition(list) - state.Start;
        if (Math.Abs(offset.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(offset.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var item = list.ItemContainerGenerator.ItemFromContainer(state.Container);
        if (item == DependencyProperty.UnsetValue)
        {
            list.ClearValue(StateProperty);
            return;
        }

        state.Container.Opacity = 0.5;
        try
        {
            DragDrop.DoDragDrop(state.Container, new DataObject(DataFormat, item), DragDropEffects.Move);
        }
        finally
        {
            state.Container.Opacity = 1;
            RemoveIndicator(state);
            list.ClearValue(StateProperty);
        }
    }

    private static void OnDragOver(object sender, DragEventArgs e)
    {
        var list = (ItemsControl)sender;
        e.Handled = true;
        if (list.GetValue(StateProperty) is not DragState state || !e.Data.GetDataPresent(DataFormat))
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        e.Effects = DragDropEffects.Move;
        var insertBefore = GetInsertionIndex(list, e.GetPosition(list).Y);
        ShowIndicator(list, state, insertBefore);
        AutoScroll(list, e);
    }

    private static void OnDragLeave(object sender, DragEventArgs e)
    {
        if (((ItemsControl)sender).GetValue(StateProperty) is DragState state)
        {
            RemoveIndicator(state);
        }
    }

    private static void OnDrop(object sender, DragEventArgs e)
    {
        var list = (ItemsControl)sender;
        e.Handled = true;
        if (list.GetValue(StateProperty) is not DragState state || e.Data.GetData(DataFormat) is not { } item)
        {
            return;
        }

        RemoveIndicator(state);
        var sourceIndex = list.Items.IndexOf(item);
        var newIndex = GetNewIndex(sourceIndex, GetInsertionIndex(list, e.GetPosition(list).Y));
        var move = new ItemMove(item, newIndex);
        if (sourceIndex >= 0 && newIndex != sourceIndex && GetCommand(list) is { } command && command.CanExecute(move))
        {
            command.Execute(move);
        }
    }

    private static int GetInsertionIndex(ItemsControl list, double y)
    {
        var middles = new List<double>(list.Items.Count);
        for (var i = 0; i < list.Items.Count; i++)
        {
            if (list.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement container)
            {
                middles.Add(container.TranslatePoint(new Point(0, container.ActualHeight / 2), list).Y);
            }
        }

        return GetInsertionIndex(middles, y);
    }

    /// <summary>True when the press starts on a control that handles the mouse itself (button, toggle, text box…).</summary>
    private static bool IsInteractive(DependencyObject source, ItemsControl list)
    {
        for (var node = source; node is not null && node != list; node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
        {
            if (node is ButtonBase or TextBoxBase or Thumb or ScrollBar or ComboBox or Slider)
            {
                return true;
            }
        }

        return false;
    }

    private static void ShowIndicator(ItemsControl list, DragState state, int insertBefore)
    {
        var count = list.Items.Count;
        if (count == 0)
        {
            return;
        }

        var atEnd = insertBefore >= count;
        if (list.ItemContainerGenerator.ContainerFromIndex(atEnd ? count - 1 : insertBefore) is not FrameworkElement target)
        {
            return;
        }

        if (state.Indicator is { } existing && (existing.AdornedElement != target || existing.AtBottom != atEnd))
        {
            RemoveIndicator(state);
        }

        if (state.Indicator is null && AdornerLayer.GetAdornerLayer(target) is { } layer)
        {
            state.Indicator = new InsertionLineAdorner(target, atEnd, list.TryFindResource("SystemAccentColorPrimaryBrush") as Brush ?? SystemColors.HighlightBrush);
            layer.Add(state.Indicator);
        }
    }

    private static void RemoveIndicator(DragState state)
    {
        if (state.Indicator is { } indicator)
        {
            AdornerLayer.GetAdornerLayer(indicator.AdornedElement)?.Remove(indicator);
            state.Indicator = null;
        }
    }

    private static void AutoScroll(ItemsControl list, DragEventArgs e)
    {
        DependencyObject? node = list;
        while (node is not null and not ScrollViewer)
        {
            node = VisualTreeHelper.GetParent(node);
        }

        if (node is not ScrollViewer viewer)
        {
            return;
        }

        var y = e.GetPosition(viewer).Y;
        if (y < AutoScrollMargin)
        {
            viewer.LineUp();
        }
        else if (y > viewer.ViewportHeight - AutoScrollMargin)
        {
            viewer.LineDown();
        }
    }

    private sealed class DragState(FrameworkElement container, Point start)
    {
        public FrameworkElement Container { get; } = container;

        public Point Start { get; } = start;

        public InsertionLineAdorner? Indicator { get; set; }
    }

    /// <summary>Horizontal line drawn just above (or below) an item: where the dragged item will land.</summary>
    private sealed class InsertionLineAdorner : Adorner
    {
        private readonly Pen _pen;

        public InsertionLineAdorner(UIElement adornedElement, bool atBottom, Brush brush)
            : base(adornedElement)
        {
            AtBottom = atBottom;
            IsHitTestVisible = false;
            _pen = new Pen(brush, 3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            _pen.Freeze();
        }

        public bool AtBottom { get; }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var size = AdornedElement.RenderSize;

            // Items have an 8 px gap below them: draw in the middle of the gap.
            var y = AtBottom ? size.Height - 4 : -4;
            drawingContext.DrawLine(_pen, new Point(4, y), new Point(size.Width - 4, y));
        }
    }
}
