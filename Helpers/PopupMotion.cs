using System;

namespace JumpListLauncher.Helpers;

/// <summary>
/// The popup's way in and out: it pops up from the taskbar like a drop of water (rises, goes too far,
/// bounces back once, settles) and drops back down when it closes. Only the numbers; MainWindow moves the window.
/// </summary>
internal static class PopupMotion
{
    /// <summary>How far from its resting place the popup starts, towards the taskbar (DIPs).</summary>
    public const double ShowDistance = 36;
    /// <summary>The spring is at rest for the eye by now; the popup is put in its place.</summary>
    public const double ShowSeconds = 0.37;
    private const double ShowFadeSeconds = 0.08;

    /// <summary>How far the popup falls while it fades out (DIPs).</summary>
    public const double HideDistance = 18;
    public const double HideSeconds = 0.13;

    // An underdamped spring: reaches the resting place after ~0.09 s, goes ~10 DIPs past it (27 %), comes
    // back ~3 DIPs short of it, then settles. With more damping the bounce is too small to be seen.
    private const double Frequency = 24; // rad/s
    private const double Damping = 0.38;

    /// <summary>
    /// A frame that took long (the first one, a busy machine) must not skip the motion: time moves on by at
    /// most this much per frame.
    /// </summary>
    public const double MaxFrameSeconds = 1.0 / 30;

    /// <summary>
    /// Where the popup is on its way in: 1 at the start, 0 at rest, below 0 while it is past its resting place.
    /// </summary>
    public static double ShowOffset(double seconds)
    {
        if (seconds <= 0) return 1;
        if (seconds >= ShowSeconds) return 0;

        double damped = Frequency * Math.Sqrt(1 - Damping * Damping);
        double decay = Math.Exp(-Damping * Frequency * seconds);
        return decay * (Math.Cos(damped * seconds) + Damping * Frequency / damped * Math.Sin(damped * seconds));
    }

    /// <summary>0 → 1, quickly: the popup is fully there before it reaches its place.</summary>
    public static double ShowOpacity(double seconds)
    {
        double p = Math.Clamp(seconds / ShowFadeSeconds, 0, 1);
        return 1 - (1 - p) * (1 - p);
    }

    /// <summary>How far the popup has fallen on its way out: 0 → 1, picking up speed.</summary>
    public static double HideOffset(double seconds)
    {
        double p = Math.Clamp(seconds / HideSeconds, 0, 1);
        return p * p;
    }

    /// <summary>1 → 0, slowly at first: the fall is seen before the popup is gone.</summary>
    public static double HideOpacity(double seconds)
    {
        double p = Math.Clamp(seconds / HideSeconds, 0, 1);
        return 1 - p * p;
    }
}
