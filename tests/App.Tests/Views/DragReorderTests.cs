using Otools.Net.StartAsAdmin.App.Views.Behaviors;

namespace Otools.Net.StartAsAdmin.App.Tests.Views;

public sealed class DragReorderTests
{
    // Three items, 100 px high each: middles at 50, 150, 250.
    private static readonly double[] Middles = [50, 150, 250];

    [Theory]
    [InlineData(-10, 0)]
    [InlineData(49, 0)]
    [InlineData(51, 1)]
    [InlineData(149, 1)]
    [InlineData(200, 2)]
    [InlineData(251, 3)]
    [InlineData(1000, 3)]
    public void InsertionIndex_IsBeforeFirstItemWhoseMiddleIsBelowPointer(double y, int expected) =>
        Assert.Equal(expected, DragReorder.GetInsertionIndex(Middles, y));

    [Fact]
    public void InsertionIndex_EmptyList_IsZero() => Assert.Equal(0, DragReorder.GetInsertionIndex([], 42));

    [Theory]
    [InlineData(0, 0, 0)] // dropped on its own top edge
    [InlineData(0, 1, 0)] // dropped on its own bottom edge
    [InlineData(0, 2, 1)] // first moved below the second
    [InlineData(0, 3, 2)] // first moved to the end
    [InlineData(2, 0, 0)] // last moved to the top
    [InlineData(2, 1, 1)] // last moved above the second
    [InlineData(1, 3, 2)]
    public void NewIndex_AccountsForTheDraggedItemLeavingItsPlace(int source, int insertBefore, int expected) =>
        Assert.Equal(expected, DragReorder.GetNewIndex(source, insertBefore));
}
