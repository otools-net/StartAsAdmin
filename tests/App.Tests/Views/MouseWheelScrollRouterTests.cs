using Otools.Net.StartAsAdmin.App.Views.Behaviors;

namespace Otools.Net.StartAsAdmin.App.Tests.Views;

public sealed class MouseWheelScrollRouterTests
{
    private const int Down = -120;
    private const int Up = 120;

    [Fact]
    public void InnermostCanScroll_ScrollsInnermost() =>
        Assert.Equal(0, MouseWheelScrollRouter.SelectTarget([new ScrollState(0, 100), new ScrollState(0, 500)], Down));

    [Fact]
    public void InnermostFits_ScrollsParent() =>
        Assert.Equal(1, MouseWheelScrollRouter.SelectTarget([new ScrollState(0, 0), new ScrollState(0, 500)], Down));

    [Fact]
    public void InnermostAtBottom_ScrollsNextAncestorThatCanMove() =>
        Assert.Equal(2, MouseWheelScrollRouter.SelectTarget(
            [new ScrollState(100, 100), new ScrollState(300, 300), new ScrollState(0, 500)], Down));

    [Fact]
    public void InnermostAtTop_ScrollingUp_ScrollsParent() =>
        Assert.Equal(1, MouseWheelScrollRouter.SelectTarget([new ScrollState(0, 100), new ScrollState(250, 500)], Up));

    [Fact]
    public void NothingCanMove_ReturnsNull() =>
        Assert.Null(MouseWheelScrollRouter.SelectTarget([new ScrollState(0, 0), new ScrollState(0, 500)], Up));

    [Fact]
    public void EmptyChain_ReturnsNull() =>
        Assert.Null(MouseWheelScrollRouter.SelectTarget([], Down));
}
