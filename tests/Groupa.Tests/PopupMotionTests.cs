using System.Runtime.InteropServices;
using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>The popup's way in (up from the taskbar, too far, a bounce back) and out (down and gone).</summary>
public class PopupMotionTests
{
    private static IEnumerable<double> Times(double until, double step = 0.001)
    {
        for (double t = 0; t <= until; t += step) yield return t;
    }

    [Fact]
    public void ItStartsAwayFromItsPlaceAndUnseen()
    {
        Assert.Equal(1, PopupMotion.ShowOffset(0));
        Assert.Equal(0, PopupMotion.ShowOpacity(0));
        Assert.Equal(1, PopupMotion.ShowOffset(-1));
        Assert.Equal(0, PopupMotion.ShowOpacity(-1));
    }

    [Fact]
    public void ItReachesItsPlaceInAboutATenthOfASecond()
    {
        double arrival = Times(PopupMotion.ShowSeconds).First(t => PopupMotion.ShowOffset(t) <= 0);
        Assert.InRange(arrival, 0.08, 0.12);
    }

    [Fact]
    public void ItGoesTooFarAndBouncesBack()
    {
        var offsets = Times(PopupMotion.ShowSeconds).Select(PopupMotion.ShowOffset).ToList();
        double furthest = offsets.Min();

        // A bounce anyone sees (several pixels), but the popup does not fly off
        Assert.InRange(furthest, -0.32, -0.2);
        Assert.InRange(-furthest * PopupMotion.ShowDistance, 7, 12);

        // Every turn is much smaller than the one before: one clear bounce, not a wobble
        var turns = new List<double>();
        for (int i = 1; i < offsets.Count - 1; i++)
        {
            if ((offsets[i] - offsets[i - 1]) * (offsets[i + 1] - offsets[i]) < 0) turns.Add(Math.Abs(offsets[i]));
        }
        Assert.InRange(turns.Count, 2, 3);
        Assert.All(turns.Zip(turns.Skip(1)), pair => Assert.True(pair.Second < pair.First * 0.35));
    }

    [Fact]
    public void ItIsFullyThereBeforeItArrives()
    {
        double arrival = Times(PopupMotion.ShowSeconds).First(t => PopupMotion.ShowOffset(t) <= 0);
        Assert.Equal(1, PopupMotion.ShowOpacity(arrival));

        var opacities = Times(PopupMotion.ShowSeconds).Select(PopupMotion.ShowOpacity).ToList();
        Assert.All(opacities.Zip(opacities.Skip(1)), pair => Assert.True(pair.Second >= pair.First));
        Assert.All(opacities, o => Assert.InRange(o, 0, 1));
    }

    [Fact]
    public void ItEndsAtRestWithoutAJump()
    {
        Assert.Equal(0, PopupMotion.ShowOffset(PopupMotion.ShowSeconds));
        Assert.Equal(0, PopupMotion.ShowOffset(10));
        Assert.Equal(1, PopupMotion.ShowOpacity(10));

        // Putting it in its place at the end moves it by less than a pixel
        double justBefore = PopupMotion.ShowOffset(PopupMotion.ShowSeconds - 0.0001);
        Assert.True(Math.Abs(justBefore) * PopupMotion.ShowDistance < 1);
    }

    [Fact]
    public void ItNeverStartsFurtherAwayThanItBegan()
    {
        Assert.All(Times(PopupMotion.ShowSeconds), t => Assert.True(PopupMotion.ShowOffset(t) <= 1));
    }

    [Fact]
    public void OnItsWayOutItFallsFasterAndFaster()
    {
        Assert.Equal(0, PopupMotion.HideOffset(0));
        Assert.Equal(1, PopupMotion.HideOffset(PopupMotion.HideSeconds));
        Assert.Equal(1, PopupMotion.HideOffset(10));

        var steps = Times(PopupMotion.HideSeconds).Select(PopupMotion.HideOffset).ToList();
        var speeds = steps.Zip(steps.Skip(1), (a, b) => b - a).ToList();
        Assert.All(speeds, s => Assert.True(s >= 0));
        Assert.True(speeds.Last() > speeds.First());
        Assert.True(PopupMotion.HideOffset(PopupMotion.HideSeconds / 2) < 0.5);
    }

    [Fact]
    public void OnItsWayOutTheFallIsSeenBeforeItIsGone()
    {
        Assert.Equal(1, PopupMotion.HideOpacity(0));
        Assert.Equal(0, PopupMotion.HideOpacity(PopupMotion.HideSeconds));
        Assert.Equal(0, PopupMotion.HideOpacity(10));
        Assert.True(PopupMotion.HideOpacity(PopupMotion.HideSeconds / 2) > 0.5);

        var opacities = Times(PopupMotion.HideSeconds).Select(PopupMotion.HideOpacity).ToList();
        Assert.All(opacities.Zip(opacities.Skip(1)), pair => Assert.True(pair.Second <= pair.First));
    }

    [Fact]
    public void BothWaysAreShort()
    {
        // The popup is a tool: it must not make anyone wait. (It is in its place after a tenth of a second,
        // see above; the rest of the time it only settles.)
        Assert.True(PopupMotion.ShowSeconds <= 0.4);
        Assert.True(PopupMotion.HideSeconds <= 0.15);
    }

    // === Keeping the window layered (WindowOpacity.KeepLayered) ===

    private const int WM_STYLECHANGING = 0x007C;
    private const int GWL_STYLE = -16;
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_LAYERED = 0x80000;
    private const int WS_EX_TOPMOST = 0x8;

    /// <summary>A STYLESTRUCT as WM_STYLECHANGING carries it; returns the new style after the call.</summary>
    private static (bool Handled, int StyleNew) StyleChanging(int msg, IntPtr which, int styleNew, bool layered)
    {
        IntPtr style = Marshal.AllocHGlobal(8);
        try
        {
            Marshal.WriteInt32(style, 0, WS_EX_TOPMOST | WS_EX_LAYERED);
            Marshal.WriteInt32(style, 4, styleNew);
            bool handled = WindowOpacity.KeepLayered(msg, which, style, layered);
            return (handled, Marshal.ReadInt32(style, 4));
        }
        finally
        {
            Marshal.FreeHGlobal(style);
        }
    }

    [Fact]
    public void ALayeredPopupKeepsItsStyleWhenItIsTakenOff()
    {
        var (handled, style) = StyleChanging(WM_STYLECHANGING, new IntPtr(GWL_EXSTYLE), WS_EX_TOPMOST, layered: true);
        Assert.True(handled);
        Assert.Equal(WS_EX_TOPMOST | WS_EX_LAYERED, style);
    }

    [Fact]
    public void TheIndexAlsoArrivesAsAnUnsigned32BitValue()
    {
        var (handled, style) = StyleChanging(WM_STYLECHANGING, new IntPtr(0xFFFFFFECL), WS_EX_TOPMOST, layered: true);
        Assert.True(handled);
        Assert.Equal(WS_EX_TOPMOST | WS_EX_LAYERED, style);
    }

    [Fact]
    public void AnOrdinaryWindowIsLeftToWpf()
    {
        var (handled, style) = StyleChanging(WM_STYLECHANGING, new IntPtr(GWL_EXSTYLE), WS_EX_TOPMOST, layered: false);
        Assert.False(handled);
        Assert.Equal(WS_EX_TOPMOST, style);
    }

    [Fact]
    public void OtherStyleChangesAndMessagesAreLeftAlone()
    {
        var (handled, style) = StyleChanging(WM_STYLECHANGING, new IntPtr(GWL_STYLE), 0x10000000, layered: true);
        Assert.False(handled);
        Assert.Equal(0x10000000, style);

        (handled, style) = StyleChanging(0x007D /* WM_STYLECHANGED */, new IntPtr(GWL_EXSTYLE), WS_EX_TOPMOST, layered: true);
        Assert.False(handled);
        Assert.Equal(WS_EX_TOPMOST, style);

        Assert.False(WindowOpacity.KeepLayered(WM_STYLECHANGING, new IntPtr(GWL_EXSTYLE), IntPtr.Zero, layered: true));
    }
}
