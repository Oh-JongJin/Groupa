using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>
/// Which key events the hotkey box keeps from Windows while it waits for a combination. (The hook itself
/// is not installed here: it would act on the keyboard of whoever runs the tests.)
/// </summary>
public class WinKeyBlockerTests
{
    private const int Left = WinKeyBlocker.VK_LWIN, Right = WinKeyBlocker.VK_RWIN, K = 0x4B, Shift = 0xA0;

    [Fact]
    public void AWinKeyIsKeptBackOnItsWayDownAndUp()
    {
        var keys = new WinKeyBlocker.HeldKeys();
        Assert.False(keys.Any);

        Assert.True(keys.KeepBack(Left, down: true));
        Assert.True(keys.Any);
        Assert.True(keys.KeepBack(Left, down: true)); // auto-repeat while held
        Assert.True(keys.KeepBack(Left, down: false));
        Assert.False(keys.Any);
    }

    [Fact]
    public void EveryOtherKeyGoesThrough()
    {
        var keys = new WinKeyBlocker.HeldKeys();
        Assert.False(keys.KeepBack(K, down: true));
        Assert.False(keys.KeepBack(Shift, down: true));

        // also while a Win key is held: the box sees K and knows from Any that Win is down
        keys.KeepBack(Right, down: true);
        Assert.False(keys.KeepBack(K, down: true));
        Assert.False(keys.KeepBack(K, down: false));
        Assert.True(keys.Any);
    }

    [Fact]
    public void AReleaseWhosePressWasNotKeptBackGoesThrough()
    {
        // The key was already down when the box got the focus: Windows saw the press, so it must see
        // the release too, or it would go on thinking the key is held
        var keys = new WinKeyBlocker.HeldKeys();
        Assert.False(keys.KeepBack(Left, down: false));
        Assert.False(keys.Any);
    }

    [Fact]
    public void TheTwoWinKeysAreTrackedApart()
    {
        var keys = new WinKeyBlocker.HeldKeys();
        keys.KeepBack(Left, down: true);
        Assert.False(keys.KeepBack(Right, down: false)); // the right one was never pressed
        Assert.True(keys.Any);
        keys.KeepBack(Right, down: true);
        Assert.True(keys.KeepBack(Left, down: false));
        Assert.True(keys.Any);
        Assert.True(keys.KeepBack(Right, down: false));
        Assert.False(keys.Any);

        keys.KeepBack(Left, down: true);
        keys.Clear();
        Assert.False(keys.Any);
        Assert.False(keys.KeepBack(Left, down: false));
    }
}
