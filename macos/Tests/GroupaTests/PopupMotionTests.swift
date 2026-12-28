import XCTest
import AppKit
@testable import Groupa

/// The popup's way in (out of the menu bar, too far, a bounce back) and out (back and gone).
final class PopupMotionTests: XCTestCase {
    private func times(_ until: Double, step: Double = 0.001) -> [Double] {
        Array(stride(from: 0, through: until, by: step))
    }

    private var arrival: Double {
        times(PopupMotion.showSeconds).first { PopupMotion.showOffset($0) <= 0 }!
    }

    func testItStartsAwayFromItsPlaceAndUnseen() {
        XCTAssertEqual(PopupMotion.showOffset(0), 1)
        XCTAssertEqual(PopupMotion.showOpacity(0), 0)
        XCTAssertEqual(PopupMotion.showOffset(-1), 1)
        XCTAssertEqual(PopupMotion.showOpacity(-1), 0)
    }

    func testItReachesItsPlaceInAboutATenthOfASecond() {
        XCTAssertGreaterThanOrEqual(arrival, 0.08)
        XCTAssertLessThanOrEqual(arrival, 0.12)
    }

    func testItGoesTooFarAndBouncesBack() {
        let offsets = times(PopupMotion.showSeconds).map(PopupMotion.showOffset)
        let furthest = offsets.min()!

        // A bounce anyone sees (several points), but the popup does not fly off
        XCTAssertGreaterThanOrEqual(furthest, -0.32)
        XCTAssertLessThanOrEqual(furthest, -0.2)
        XCTAssertGreaterThanOrEqual(-furthest * PopupMotion.showDistance, 7)
        XCTAssertLessThanOrEqual(-furthest * PopupMotion.showDistance, 12)

        // Every turn is much smaller than the one before: one clear bounce, not a wobble
        var turns: [Double] = []
        for i in 1..<(offsets.count - 1) where (offsets[i] - offsets[i - 1]) * (offsets[i + 1] - offsets[i]) < 0 {
            turns.append(abs(offsets[i]))
        }
        XCTAssertTrue((2...3).contains(turns.count), "\(turns)")
        for (earlier, later) in zip(turns, turns.dropFirst()) {
            XCTAssertLessThan(later, earlier * 0.35)
        }
    }

    func testItIsFullyThereBeforeItArrives() {
        XCTAssertEqual(PopupMotion.showOpacity(arrival), 1)

        let opacities = times(PopupMotion.showSeconds).map(PopupMotion.showOpacity)
        for (earlier, later) in zip(opacities, opacities.dropFirst()) {
            XCTAssertGreaterThanOrEqual(later, earlier)
        }
        XCTAssertTrue(opacities.allSatisfy { (0...1).contains($0) })
    }

    func testItEndsAtRestWithoutAJump() {
        XCTAssertEqual(PopupMotion.showOffset(PopupMotion.showSeconds), 0)
        XCTAssertEqual(PopupMotion.showOffset(10), 0)
        XCTAssertEqual(PopupMotion.showOpacity(10), 1)

        // Putting it in its place at the end moves it by less than a point
        let justBefore = PopupMotion.showOffset(PopupMotion.showSeconds - 0.0001)
        XCTAssertLessThan(abs(justBefore) * PopupMotion.showDistance, 1)
    }

    func testItNeverStartsFurtherAwayThanItBegan() {
        XCTAssertTrue(times(PopupMotion.showSeconds).allSatisfy { PopupMotion.showOffset($0) <= 1 })
    }

    func testOnItsWayOutItGoesFasterAndFaster() {
        XCTAssertEqual(PopupMotion.hideOffset(0), 0)
        XCTAssertEqual(PopupMotion.hideOffset(PopupMotion.hideSeconds), 1)
        XCTAssertEqual(PopupMotion.hideOffset(10), 1)

        let offsets = times(PopupMotion.hideSeconds).map(PopupMotion.hideOffset)
        let steps = zip(offsets, offsets.dropFirst()).map { $1 - $0 }
        XCTAssertTrue(steps.allSatisfy { $0 > 0 })
        for (earlier, later) in zip(steps, steps.dropFirst()) {
            XCTAssertGreaterThanOrEqual(later, earlier - 1e-12)
        }
    }

    func testOnItsWayOutItIsSeenMovingBeforeItIsGone() {
        XCTAssertEqual(PopupMotion.hideOpacity(0), 1)
        XCTAssertEqual(PopupMotion.hideOpacity(PopupMotion.hideSeconds), 0)
        XCTAssertEqual(PopupMotion.hideOpacity(10), 0)

        // Halfway through it is still mostly there
        XCTAssertGreaterThan(PopupMotion.hideOpacity(PopupMotion.hideSeconds / 2), 0.7)
        let opacities = times(PopupMotion.hideSeconds).map(PopupMotion.hideOpacity)
        for (earlier, later) in zip(opacities, opacities.dropFirst()) {
            XCTAssertLessThanOrEqual(later, earlier)
        }
    }

    func testBothWaysAreShort() {
        // The popup is a tool: it must not make anyone wait. (It is in its place after a tenth of a second,
        // see above; the rest of the time it only settles.)
        XCTAssertLessThanOrEqual(PopupMotion.showSeconds, 0.4)
        XCTAssertLessThanOrEqual(PopupMotion.hideSeconds, 0.15)
    }
}

/// The window on those numbers. A window that is never put on screen, and a clock moved by hand.
final class PopoverMotionTests: XCTestCase {
    private var window: NSWindow!
    private var motion: PopoverMotion!
    private var clock = 0.0
    private let rest = NSPoint(x: 400, y: 300)

    override func setUp() {
        super.setUp()
        _ = NSApplication.shared
        window = NSWindow(contentRect: NSRect(origin: rest, size: NSSize(width: 280, height: 200)),
                          styleMask: .borderless, backing: .buffered, defer: true)
        window.isReleasedWhenClosed = false
        motion = PopoverMotion()
        motion.ticks = false
        clock = 100
        motion.now = { [unowned self] in clock }
    }

    override func tearDown() {
        motion.reset()
        window.close()
        window = nil
        motion = nil
        super.tearDown()
    }

    /// Frames of 1/120 s until `seconds` have passed.
    private func run(_ seconds: Double, each: (() -> Void)? = nil) {
        let frames = Int((seconds * 120).rounded(.up))
        for _ in 0..<frames {
            clock += 1.0 / 120
            motion.step(clock)
            each?()
        }
    }

    func testItStartsTowardsTheMenuBarAndUnseen() {
        motion.show(window, hangsFromAbove: true)
        XCTAssertEqual(window.frame.origin.x, rest.x)
        XCTAssertEqual(window.frame.origin.y, rest.y + PopupMotion.showDistance, accuracy: 0.5)
        XCTAssertEqual(window.alphaValue, 0)
        XCTAssertFalse(motion.isHiding)
    }

    func testItStartsBelowWhenItHangsFromBelow() {
        motion.show(window, hangsFromAbove: false)
        XCTAssertEqual(window.frame.origin.y, rest.y - PopupMotion.showDistance, accuracy: 0.5)
    }

    func testItGoesPastItsPlaceAndEndsExactlyThere() {
        motion.show(window, hangsFromAbove: true)
        var lowest = Double.infinity
        var sideways = false
        run(PopupMotion.showSeconds + 0.05) { [self] in
            lowest = min(lowest, window.frame.origin.y)
            if window.frame.origin.x != rest.x { sideways = true }
        }
        XCTAssertLessThan(lowest, rest.y - 7, "past its place, away from the menu bar")
        XCTAssertGreaterThan(lowest, rest.y - 12)
        XCTAssertFalse(sideways)
        XCTAssertEqual(window.frame.origin, rest)
        XCTAssertEqual(window.alphaValue, 1)
    }

    func testItIsFullyThereAfterATenthOfASecond() {
        motion.show(window, hangsFromAbove: true)
        run(0.1)
        XCTAssertEqual(window.alphaValue, 1)
    }

    func testALongFrameDoesNotSkipTheMotion() {
        motion.show(window, hangsFromAbove: true)
        clock += 5 // the first frame took forever
        motion.step(clock)
        XCTAssertGreaterThan(window.frame.origin.y, rest.y, "still on its way, not put in its place")
        XCTAssertLessThan(window.alphaValue, 1)
    }

    func testANewPlaceFromThePopoverIsWhereItEnds() {
        motion.show(window, hangsFromAbove: true)
        run(0.05)
        // The popover's content changed size: it puts its window somewhere else, at rest
        let moved = NSPoint(x: 380, y: 260)
        window.setFrameOrigin(moved)
        run(PopupMotion.showSeconds)
        XCTAssertEqual(window.frame.origin, moved)
    }

    func testOnItsWayOutItGoesBackTowardsTheMenuBarAndIsGone() {
        motion.show(window, hangsFromAbove: true)
        run(PopupMotion.showSeconds + 0.05)

        var closed = 0
        XCTAssertTrue(motion.hide { closed += 1 })
        XCTAssertTrue(motion.isHiding)
        XCTAssertTrue(window.ignoresMouseEvents, "as good as closed: clicks go through")
        XCTAssertEqual(closed, 0)

        run(PopupMotion.hideSeconds / 2)
        XCTAssertGreaterThan(window.frame.origin.y, rest.y)
        XCTAssertLessThan(window.frame.origin.y, rest.y + PopupMotion.hideDistance)
        XCTAssertGreaterThan(window.alphaValue, 0.5)
        XCTAssertEqual(closed, 0)

        run(PopupMotion.hideSeconds)
        XCTAssertEqual(closed, 1)
        XCTAssertEqual(window.alphaValue, 0)
        // (unseen by now, so it is left where its last frame put it)
        XCTAssertGreaterThan(window.frame.origin.y, rest.y + PopupMotion.hideDistance * 0.8)
        XCTAssertLessThanOrEqual(window.frame.origin.y, rest.y + PopupMotion.hideDistance)
        XCTAssertFalse(motion.isHiding)

        run(1)
        XCTAssertEqual(closed, 1, "closed once")
    }

    func testAskedToCloseTwiceItClosesOnce() {
        motion.show(window, hangsFromAbove: true)
        run(PopupMotion.showSeconds + 0.05)
        var first = 0, second = 0
        XCTAssertTrue(motion.hide { first += 1 })
        run(0.05)
        XCTAssertTrue(motion.hide { second += 1 }, "still on its way out: not closed by the caller either")
        run(1)
        XCTAssertEqual(first, 1)
        XCTAssertEqual(second, 0)
    }

    func testClosedWhileStillOnItsWayInItLeavesFromWhereItIs() {
        motion.show(window, hangsFromAbove: true)
        run(0.03)
        let y = window.frame.origin.y
        let alpha = window.alphaValue
        XCTAssertGreaterThan(y, rest.y)
        XCTAssertLessThan(alpha, 1)

        var closed = 0
        XCTAssertTrue(motion.hide { closed += 1 })
        var jumped = false
        var before = y
        run(PopupMotion.hideSeconds + 0.05) { [self] in
            if abs(window.frame.origin.y - before) > 6 { jumped = true }
            before = window.frame.origin.y
            XCTAssertLessThanOrEqual(window.alphaValue, alpha)
        }
        XCTAssertFalse(jumped)
        XCTAssertEqual(closed, 1)
        XCTAssertEqual(window.alphaValue, 0)
    }

    func testAPopoverShownWithoutMotionIsClosedRightAway() {
        var closed = 0
        XCTAssertFalse(motion.hide { closed += 1 })
        XCTAssertEqual(closed, 0, "the caller closes it")
        XCTAssertFalse(motion.isHiding)
    }

    func testAfterClosingTheWindowIsWholeForNextTime() {
        motion.show(window, hangsFromAbove: true)
        run(0.02)
        XCTAssertTrue(motion.hide {})
        run(0.02)
        motion.reset() // closed by something else meanwhile
        XCTAssertEqual(window.alphaValue, 1)
        XCTAssertFalse(window.ignoresMouseEvents)
        XCTAssertFalse(motion.isHiding)

        let origin = window.frame.origin
        run(1)
        XCTAssertEqual(window.frame.origin, origin, "nothing moves it any more")
        XCTAssertFalse(motion.hide {}, "and it is not this popover's motion any more")
    }

    func testShownAgainItStartsOver() {
        motion.show(window, hangsFromAbove: true)
        run(PopupMotion.showSeconds + 0.05)
        XCTAssertTrue(motion.hide {})
        run(PopupMotion.hideSeconds + 0.05)
        motion.reset()

        window.setFrameOrigin(rest) // the popover shows it in its place again
        motion.show(window, hangsFromAbove: true)
        XCTAssertEqual(window.alphaValue, 0)
        XCTAssertEqual(window.frame.origin.y, rest.y + PopupMotion.showDistance, accuracy: 0.5)
        run(PopupMotion.showSeconds + 0.05)
        XCTAssertEqual(window.frame.origin, rest)
        XCTAssertEqual(window.alphaValue, 1)
        XCTAssertFalse(window.ignoresMouseEvents)
    }
}
