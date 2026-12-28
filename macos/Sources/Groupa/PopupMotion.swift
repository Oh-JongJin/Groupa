import AppKit
import QuartzCore

/// The popup's way in and out, with the numbers of the Windows app (Helpers/PopupMotion.cs): it comes out
/// of the menu bar like a drop of water (falls, goes too far, bounces back once, settles) and goes back up
/// when it closes. Only the numbers; PopoverMotion moves the window.
enum PopupMotion {
    /// How far from its resting place the popup starts, towards what it hangs from (points).
    static let showDistance = 36.0
    /// The spring is at rest for the eye by now; the popup is put in its place.
    static let showSeconds = 0.37
    private static let showFadeSeconds = 0.08

    /// How far the popup goes back while it fades out (points).
    static let hideDistance = 18.0
    static let hideSeconds = 0.13

    // An underdamped spring: reaches the resting place after ~0.09 s, goes ~10 points past it (27 %), comes
    // back ~3 points short of it, then settles. With more damping the bounce is too small to be seen.
    private static let frequency = 24.0 // rad/s
    private static let damping = 0.38

    /// A frame that took long (the first one, a busy machine) must not skip the motion: time moves on by at
    /// most this much per frame.
    static let maxFrameSeconds = 1.0 / 30

    /// Where the popup is on its way in: 1 at the start, 0 at rest, below 0 while it is past its resting place.
    static func showOffset(_ seconds: Double) -> Double {
        if seconds <= 0 { return 1 }
        if seconds >= showSeconds { return 0 }

        let damped = frequency * (1 - damping * damping).squareRoot()
        let decay = exp(-damping * frequency * seconds)
        return decay * (cos(damped * seconds) + damping * frequency / damped * sin(damped * seconds))
    }

    /// 0 → 1, quickly: the popup is fully there before it reaches its place.
    static func showOpacity(_ seconds: Double) -> Double {
        let p = min(max(seconds / showFadeSeconds, 0), 1)
        return 1 - (1 - p) * (1 - p)
    }

    /// How far the popup has gone on its way out: 0 → 1, picking up speed.
    static func hideOffset(_ seconds: Double) -> Double {
        let p = min(max(seconds / hideSeconds, 0), 1)
        return p * p
    }

    /// 1 → 0, slowly at first: the move is seen before the popup is gone.
    static func hideOpacity(_ seconds: Double) -> Double {
        let p = min(max(seconds / hideSeconds, 0), 1)
        return 1 - p * p
    }

    /// Not with "Reduce motion" turned on in the system's accessibility settings.
    static var isAllowed: Bool {
        !NSWorkspace.shared.accessibilityDisplayShouldReduceMotion
    }
}

/// Moves and fades the popover's window along PopupMotion. The popover is shown where it belongs before
/// this starts, so the keyboard works from the first frame; the motion is only what is seen.
final class PopoverMotion: NSObject {
    private enum Phase { case none, showing, hiding }

    private var phase = Phase.none
    private weak var window: NSWindow?

    /// Where the popover put its window, and where this last put it.
    private var rest = NSPoint.zero
    private var applied = NSPoint.zero
    /// +1: what the popover hangs from is above it (the menu bar), -1: below.
    private var towards: CGFloat = 1
    // How far from its resting place (towards what it hangs from) and how visible the window is right now
    private var offset = 0.0
    private var opacity = 1.0

    private var seconds = 0.0
    private var lastStep = 0.0
    private var hideFromOffset = 0.0
    private var hideFromOpacity = 1.0
    private var whenHidden: (() -> Void)?

    /// A CADisplayLink (macOS 14 and later) or a Timer.
    private var ticker: AnyObject?
    private var guardTimer: Timer?

    /// The tests move the time themselves and call `step`.
    var now: () -> Double = { CACurrentMediaTime() }
    var ticks = true

    /// The closing motion is on screen: the popup is as good as closed.
    var isHiding: Bool { phase == .hiding }

    /// Right after the popover is shown (unanimated): its first frame must not be the popup at rest.
    func show(_ window: NSWindow, hangsFromAbove: Bool) {
        stopTicking()
        self.window = window
        rest = window.frame.origin
        applied = rest
        towards = hangsFromAbove ? 1 : -1
        whenHidden = nil

        phase = .showing
        offset = PopupMotion.showDistance
        opacity = 0
        apply()
        start(PopupMotion.showSeconds)
    }

    /// Starts the way out, from wherever the window is (it may still be on its way in). `then` closes the
    /// popover. False: nothing to show (this popover was shown without motion), close right away.
    func hide(then: @escaping () -> Void) -> Bool {
        guard let window else { return false }
        if phase == .hiding { return true }

        window.ignoresMouseEvents = true
        hideFromOffset = offset
        hideFromOpacity = opacity
        whenHidden = then
        phase = .hiding
        start(PopupMotion.hideSeconds)
        return true
    }

    /// The popover is closed, by this or not: nothing moves any more and its window is whole for next time.
    func reset() {
        stopTicking()
        phase = .none
        whenHidden = nil
        if let window {
            window.alphaValue = 1
            window.ignoresMouseEvents = false
        }
        window = nil
    }

    /// One frame. `time` in seconds, from any starting point.
    func step(_ time: Double) {
        guard phase != .none else { return }
        seconds += min(max(time - lastStep, 0), PopupMotion.maxFrameSeconds)
        lastStep = time

        switch phase {
        case .showing where seconds < PopupMotion.showSeconds:
            offset = PopupMotion.showDistance * PopupMotion.showOffset(seconds)
            opacity = PopupMotion.showOpacity(seconds)
        case .hiding where seconds < PopupMotion.hideSeconds:
            offset = hideFromOffset + PopupMotion.hideDistance * PopupMotion.hideOffset(seconds)
            opacity = hideFromOpacity * PopupMotion.hideOpacity(seconds)
        default:
            end()
            return
        }
        apply()
    }

    /// The motion is over (or cut short): at rest and whole, or gone.
    private func end() {
        let ended = phase
        phase = .none
        stopTicking()

        if ended == .hiding {
            opacity = 0
            apply()
            let then = whenHidden
            whenHidden = nil
            then?()
        } else if ended == .showing {
            offset = 0
            opacity = 1
            apply()
        }
    }

    private func apply() {
        guard let window else { return }

        // The popover moved its window itself (its content changed size): that is the new resting place
        let origin = window.frame.origin
        if origin != applied { rest = origin }

        // In whole pixels, and at rest exactly where the popover put it
        let scale = max(window.backingScaleFactor, 1)
        let y = offset == 0 ? rest.y : ((rest.y + towards * offset) * scale).rounded() / scale
        let target = NSPoint(x: rest.x, y: y)
        if target != origin { window.setFrameOrigin(target) }
        applied = window.frame.origin

        if window.alphaValue != opacity { window.alphaValue = opacity }
    }

    private func start(_ duration: Double) {
        stopTicking()
        seconds = 0
        lastStep = now()
        guard ticks else { return }

        // One step per frame of the display. The screen's link and not the window's: that one may rest
        // while its window can't be seen, which is how this window starts.
        if #available(macOS 14.0, *), let screen = window?.screen ?? NSScreen.main {
            let link = screen.displayLink(target: self, selector: #selector(tick))
            link.add(to: .main, forMode: .common)
            ticker = link
        } else {
            let timer = Timer(timeInterval: 1.0 / 120, target: self, selector: #selector(tick), userInfo: nil, repeats: true)
            RunLoop.main.add(timer, forMode: .common)
            ticker = timer
        }

        // Whatever happens to those frames, the motion ends: the popup must not stay unseen with the
        // keyboard in it, or half closed
        let guardTimer = Timer(timeInterval: duration * 2 + 0.25, repeats: false) { [weak self] _ in self?.end() }
        RunLoop.main.add(guardTimer, forMode: .common)
        self.guardTimer = guardTimer
    }

    private func stopTicking() {
        if #available(macOS 14.0, *), let link = ticker as? CADisplayLink {
            link.invalidate()
        }
        (ticker as? Timer)?.invalidate()
        ticker = nil
        guardTimer?.invalidate()
        guardTimer = nil
    }

    @objc private func tick() {
        step(now())
    }
}
