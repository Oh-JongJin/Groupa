using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>
/// When the open popup is told that something outside it is being dragged (a taskbar button, which
/// takes the focus from nobody). The mouse hook itself is not installed here: it would watch the mouse of
/// whoever runs the tests.
/// </summary>
public class OutsideDragWatcherTests
{
    private const int Drag = 4; // the system's drag distance, in pixels

    [Fact]
    public void APressOutsideThatMovesFarEnoughIsADrag()
    {
        var press = new OutsideDragWatcher.Press();
        press.Down(500, 1060, outside: true);
        Assert.True(press.IsArmed);

        Assert.False(press.Moved(502, 1060, Drag, Drag)); // still a click, as far as anyone can tell
        Assert.False(press.Moved(504, 1056, Drag, Drag)); // exactly the drag distance: not yet
        Assert.True(press.Moved(505, 1060, Drag, Drag));
    }

    [Fact]
    public void ADragIsReportedOnce()
    {
        var press = new OutsideDragWatcher.Press();
        press.Down(500, 1060, outside: true);

        Assert.True(press.Moved(540, 1060, Drag, Drag));
        Assert.False(press.IsArmed);
        Assert.False(press.Moved(600, 1060, Drag, Drag));
    }

    [Fact]
    public void ADragUpOrDownCountsToo()
    {
        var press = new OutsideDragWatcher.Press();
        press.Down(500, 1060, outside: true);

        Assert.True(press.Moved(500, 1050, Drag, Drag));
    }

    [Fact]
    public void APressThatBeginsOnThePopupIsNotWatched()
    {
        // Reordering the popup's own list: the drag may well leave the popup
        var press = new OutsideDragWatcher.Press();
        press.Down(500, 800, outside: false);

        Assert.False(press.IsArmed);
        Assert.False(press.Moved(900, 1060, Drag, Drag));
    }

    [Fact]
    public void AClickOutsideIsNotADrag()
    {
        var press = new OutsideDragWatcher.Press();
        press.Down(500, 1060, outside: true);
        press.Moved(501, 1061, Drag, Drag);
        press.Up();

        Assert.False(press.IsArmed);
        Assert.False(press.Moved(900, 1060, Drag, Drag)); // the mouse moving on with no button held
    }

    [Fact]
    public void MovingWithoutAPressIsNothing()
    {
        var press = new OutsideDragWatcher.Press();

        Assert.False(press.Moved(900, 1060, Drag, Drag));
    }

    [Fact]
    public void TheNextPressStartsOver()
    {
        var press = new OutsideDragWatcher.Press();
        press.Down(500, 1060, outside: true);
        Assert.True(press.Moved(540, 1060, Drag, Drag));
        press.Up();

        press.Down(540, 1060, outside: true);
        Assert.False(press.Moved(541, 1060, Drag, Drag));
        Assert.True(press.Moved(560, 1060, Drag, Drag));
    }
}
