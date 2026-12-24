using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using JumpListLauncher.Helpers;

namespace JumpListLauncher;

// The popup's way in and out (see PopupMotion): the whole window moves and fades, backdrop and frame
// included. The window is in its resting place the moment it is shown as far as input goes: the keyboard
// works from the first frame, the motion is only what is seen.
public partial class MainWindow
{
    private enum Motion { None, Showing, Hiding }

    private Motion _motion;
    /// <summary>Decided when the popup is shown: no motion with the system's animations turned off.</summary>
    private bool _animated;
    private IntPtr _hwnd;

    // Where the window rests, and how far from it (towards the taskbar) and how visible it is right now
    private double _restLeft, _restTop;
    private bool _placed;
    private (int X, int Y) _towardsTaskbar = (0, 1);
    private double _offset;
    private double _opacity = 1;
    private double _appliedOpacity = 1;
    /// <summary>
    /// The window is a layered one (see WindowOpacity.KeepLayered). From before it is shown until it is
    /// closed: the style never changes while the popup is on screen.
    /// </summary>
    private bool _layered;

    private readonly Stopwatch _motionClock = new();
    private double _motionSeconds, _lastFrameSeconds;
    private double _hideFromOffset, _hideFromOpacity;
    private DispatcherTimer? _motionGuard;

    /// <summary>The closing motion is on screen: the popup is as good as closed.</summary>
    public bool IsHiding => _motion == Motion.Hiding;

    /// <summary>The system setting "animation effects" (off: also in a remote session).</summary>
    private static bool MotionAllowed()
    {
        try { return SystemParameters.ClientAreaAnimation && !SystemParameters.IsRemoteSession; }
        catch { return false; }
    }

    /// <summary>Before Show(): the first frame must not be the popup at rest.</summary>
    private void PrepareShowMotion()
    {
        _animated = MotionAllowed() && _hwnd != IntPtr.Zero;
        if (!_animated) return;

        _offset = PopupMotion.ShowDistance;
        _opacity = 0;
        ApplyOpacity();

        // The motion starts with the first frame drawn. Should that never come, the popup must not stay
        // unseen with the keyboard in it
        StartGuard(1.5);
    }

    /// <summary>Put the window in its resting place (or, mid-motion, where it is on the way there).</summary>
    private void PlaceAt(double left, double top)
    {
        _restLeft = left;
        _restTop = top;
        _placed = true;
        ApplyPosition();
    }

    private void ApplyPosition()
    {
        if (!_placed) return;

        // In whole pixels, so that a step too small to see is not a window move
        var dpi = VisualTreeHelper.GetDpi(this);
        double left = Math.Round((_restLeft + _towardsTaskbar.X * _offset) * dpi.DpiScaleX) / dpi.DpiScaleX;
        double top = Math.Round((_restTop + _towardsTaskbar.Y * _offset) * dpi.DpiScaleY) / dpi.DpiScaleY;
        if (!(Math.Abs(Left - left) < 0.01)) Left = left;
        if (!(Math.Abs(Top - top) < 0.01)) Top = top;
    }

    private void ApplyOpacity()
    {
        if (_opacity == _appliedOpacity || _hwnd == IntPtr.Zero) return;
        _layered = true;
        WindowOpacity.Set(_hwnd, _opacity);
        _appliedOpacity = _opacity;
    }

    private void StartShowMotion()
    {
        if (!_animated || _isClosing || _motion != Motion.None) return;
        if (_opacity >= 1) return; // the guard has put it in its place already
        _motion = Motion.Showing;
        StartFrames(PopupMotion.ShowSeconds);
    }

    /// <returns>False: nothing to show (never shown, or no animations), close right away.</returns>
    private bool StartHideMotion()
    {
        if (!_animated || !IsVisible) return false;

        MainBorder.IsHitTestVisible = false;
        _hideFromOffset = _offset; // from wherever it is: it may still be on its way in
        _hideFromOpacity = _opacity;
        _motion = Motion.Hiding;
        StartFrames(PopupMotion.HideSeconds);
        return true;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    /// <summary>Goes up with every start and stop: the pacing thread of an earlier motion sees it and ends.</summary>
    private int _pace;
    private int _frameQueued;

    /// <summary>
    /// One step per frame of the display. Not CompositionTarget.Rendering: moving the window makes WPF
    /// render, and that event then comes several times within a frame and next not for two (measured), which
    /// shows as a stutter. A thread waits for the compositor's frames instead and asks for each step.
    /// </summary>
    private void StartFrames(double seconds)
    {
        _motionSeconds = 0;
        _motionClock.Restart();
        _lastFrameSeconds = 0;

        int pace = Interlocked.Increment(ref _pace);
        double limit = seconds * 2 + 0.25;
        Task.Run(() =>
        {
            var clock = Stopwatch.StartNew();
            while (Volatile.Read(ref _pace) == pace && clock.Elapsed.TotalSeconds < limit)
            {
                // Until the next frame is composed. Where that does not wait (display off): no faster than this
                double before = clock.Elapsed.TotalMilliseconds;
                int hr;
                try { hr = DwmFlush(); } catch { hr = -1; }
                if (hr != 0 || clock.Elapsed.TotalMilliseconds - before < 2) Thread.Sleep(8);

                if (Interlocked.Exchange(ref _frameQueued, 1) != 0) continue; // the last step is still waiting
                Dispatcher.BeginInvoke(DispatcherPriority.Send, () =>
                {
                    Volatile.Write(ref _frameQueued, 0);
                    if (Volatile.Read(ref _pace) == pace) OnMotionFrame();
                });
            }
        });

        // Whatever happens to that thread, the motion ends
        StartGuard(limit);
    }

    private void StartGuard(double seconds)
    {
        _motionGuard ??= new DispatcherTimer(DispatcherPriority.Background, Dispatcher);
        _motionGuard.Stop();
        _motionGuard.Interval = TimeSpan.FromSeconds(seconds);
        _motionGuard.Tick -= OnMotionGuard;
        _motionGuard.Tick += OnMotionGuard;
        _motionGuard.Start();
    }

    private void StopFrames()
    {
        Interlocked.Increment(ref _pace);
        _motionGuard?.Stop();
        _motionClock.Stop();
    }

    private void OnMotionGuard(object? sender, EventArgs e)
    {
        if (_motion != Motion.None)
        {
            EndMotion();
            return;
        }
        _motionGuard?.Stop();
        if (!_isClosing) ShowAtRest(); // shown, but its motion never started
    }

    private void ShowAtRest()
    {
        _offset = 0;
        _opacity = 1;
        ApplyPosition();
        ApplyOpacity();
    }

    private void OnMotionFrame()
    {
        double now = _motionClock.Elapsed.TotalSeconds;
        _motionSeconds += Math.Min(now - _lastFrameSeconds, PopupMotion.MaxFrameSeconds);
        _lastFrameSeconds = now;

        switch (_motion)
        {
            case Motion.Showing when _motionSeconds < PopupMotion.ShowSeconds:
                _offset = PopupMotion.ShowDistance * PopupMotion.ShowOffset(_motionSeconds);
                _opacity = PopupMotion.ShowOpacity(_motionSeconds);
                break;
            case Motion.Hiding when _motionSeconds < PopupMotion.HideSeconds:
                _offset = _hideFromOffset + PopupMotion.HideDistance * PopupMotion.HideOffset(_motionSeconds);
                _opacity = _hideFromOpacity * PopupMotion.HideOpacity(_motionSeconds);
                break;
            default:
                EndMotion();
                return;
        }
        ApplyPosition();
        ApplyOpacity();
    }

    /// <summary>The motion is over (or cut short): at rest and ready, or closed.</summary>
    private void EndMotion()
    {
        var motion = _motion;
        _motion = Motion.None;
        StopFrames();

        if (motion == Motion.Hiding)
        {
            _opacity = 0;
            ApplyOpacity();
            FinishClose();
        }
        else if (motion == Motion.Showing)
        {
            ShowAtRest();
            FocusSearchBox();
        }
    }
}
