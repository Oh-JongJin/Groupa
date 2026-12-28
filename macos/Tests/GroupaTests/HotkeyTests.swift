import XCTest
import Carbon.HIToolbox
@testable import Groupa

final class HotkeyTests: XCTestCase {
    func testKeyNamesFollowTheWindowsPreferences() {
        XCTAssertEqual(Hotkey.keyCode(for: "G"), UInt32(kVK_ANSI_G))
        XCTAssertEqual(Hotkey.keyCode(for: "g"), UInt32(kVK_ANSI_G))
        XCTAssertEqual(Hotkey.keyCode(for: "D1"), UInt32(kVK_ANSI_1))
        XCTAssertEqual(Hotkey.keyCode(for: "D0"), UInt32(kVK_ANSI_0))
        XCTAssertEqual(Hotkey.keyCode(for: "Space"), UInt32(kVK_Space))
        XCTAssertEqual(Hotkey.keyCode(for: "F1"), UInt32(kVK_F1))
        XCTAssertEqual(Hotkey.keyCode(for: "F12"), UInt32(kVK_F12))
        XCTAssertNil(Hotkey.keyCode(for: "Tab"), "a key name only Windows knows")
        XCTAssertNil(Hotkey.keyCode(for: ""))
    }

    func testEveryKeyNameRoundTrips() {
        let letters = (UInt8(ascii: "A")...UInt8(ascii: "Z")).map { String(UnicodeScalar($0)) }
        let names = letters + (0...9).map { "D\($0)" } + (1...12).map { "F\($0)" } + ["Space"]
        for name in names {
            guard let code = Hotkey.keyCode(for: name) else { XCTFail("no key code for \(name)"); continue }
            XCTAssertEqual(Hotkey.keyName(for: UInt16(code)), name)
        }
    }

    func testModifierStringOrder() {
        XCTAssertEqual(Hotkey.modifierString([.shift, .control]), "Ctrl+Shift")
        XCTAssertEqual(Hotkey.modifierString([.command, .option, .shift, .control]), "Ctrl+Alt+Shift+Cmd")
        XCTAssertEqual(Hotkey.modifierString([]), "")
    }

    func testCarbonModifiers() {
        XCTAssertEqual(Hotkey.carbonModifiers("Ctrl+Shift"), UInt32(controlKey | shiftKey))
        XCTAssertEqual(Hotkey.carbonModifiers(" ctrl + ALT "), UInt32(controlKey | optionKey))
        XCTAssertEqual(Hotkey.carbonModifiers("Win"), UInt32(cmdKey), "the Windows key means Command here")
        XCTAssertEqual(Hotkey.carbonModifiers(""), 0)
    }

    func testAKeyPressedInTheHotkeyBox() {
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_ANSI_G), flags: [.control, .shift]),
                       .combination(modifiers: "Ctrl+Shift", key: "G"))
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_F1), flags: [.command, .function]),
                       .combination(modifiers: "Cmd", key: "F1"), "fn held for an F key is not a modifier of its own")
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_Space), flags: .option),
                       .combination(modifiers: "Alt", key: "Space"))

        // A letter alone, or with Shift, would be typing: not taken, and the box says so
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_ANSI_G), flags: []), .needsModifier)
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_ANSI_G), flags: .shift), .needsModifier)
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_F5), flags: []), .needsModifier)
        // An F key arrives with .function even when fn is not held
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_F5), flags: .function), .needsModifier)

        // fn held as if it were a modifier: it can't be one, and the box says that
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_ANSI_1), flags: .function), .fnIsNotAModifier)
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_ANSI_G), flags: [.function, .shift]), .fnIsNotAModifier)
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_Space), flags: .function), .fnIsNotAModifier)
        // With a real modifier the combination is taken, without fn in it
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_ANSI_K), flags: [.function, .control]),
                       .combination(modifiers: "Ctrl", key: "K"))

        // Keys a hotkey can't be, with or without a modifier
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_Tab), flags: .control), .unsupportedKey)
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_LeftArrow), flags: []), .unsupportedKey)
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_Return), flags: .command), .unsupportedKey)

        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_Escape), flags: []), .cancel)
        XCTAssertEqual(Hotkey.pressed(keyCode: UInt16(kVK_Escape), flags: .command), .cancel)
    }

    func testTheHintSaysWhatToPressAndWhyAKeyWasNotTaken() {
        let waiting = Hotkey.recordingHint(after: nil, language: "en", functionKeysNeedFn: false)
        XCTAssertTrue(waiting.contains("⌘ Command") && waiting.contains("Esc"), waiting)
        XCTAssertFalse(waiting.contains("fn"))
        XCTAssertTrue(Hotkey.recordingHint(after: nil, language: "en", functionKeysNeedFn: true).contains("fn"))
        let withFn = Hotkey.recordingHint(after: nil, language: "ko", functionKeysNeedFn: true)
        XCTAssertTrue(withFn.contains("fn 키") && withFn.contains("포함되지 않습니다"), withFn)

        let alone = Hotkey.recordingHint(after: .needsModifier, language: "ko", functionKeysNeedFn: true)
        XCTAssertTrue(alone.contains("단축키가 되지 않습니다") && alone.contains("⌃ Control"), alone)
        let fn = Hotkey.recordingHint(after: .fnIsNotAModifier, language: "ko", functionKeysNeedFn: true)
        XCTAssertTrue(fn.contains("fn") && fn.contains("쓸 수 없습니다") && fn.contains("⌘ Command"), fn)
        XCTAssertNotEqual(fn, alone)
        XCTAssertTrue(Hotkey.recordingHint(after: .fnIsNotAModifier, language: "en", functionKeysNeedFn: false)
            .contains("can't be part of the hotkey"))
        let unknown = Hotkey.recordingHint(after: .unsupportedKey, language: "en", functionKeysNeedFn: true)
        XCTAssertTrue(unknown.contains("can't be used") && unknown.contains("F1–F12"), unknown)
        XCTAssertNotEqual(alone, Hotkey.recordingHint(after: nil, language: "ko", functionKeysNeedFn: true))
    }

    func testFormat() {
        XCTAssertEqual(Hotkey.format(modifiers: "Ctrl+Shift", key: "G"), "⌃⇧G")
        XCTAssertEqual(Hotkey.format(modifiers: "Cmd+Alt", key: "D1"), "⌥⌘1")
        XCTAssertEqual(Hotkey.format(modifiers: "Win", key: "Space"), "⌘Space")
        XCTAssertEqual(Hotkey.format(modifiers: "Ctrl", key: "F5"), "⌃F5")
    }

    func testRisk() {
        let cases: [(String, String, Hotkey.Risk)] = [
            ("Ctrl+Shift", "G", .none), ("ctrl+shift", "g", .none), ("Ctrl+Alt", "G", .none), ("Ctrl", "G", .none),
            ("Cmd", "F5", .none), ("Alt", "F1", .none), ("Shift+Cmd", "K", .none), ("Ctrl+Alt+Cmd", "G", .none),
            // typing
            ("Alt", "G", .typing), ("Alt+Shift", "D2", .typing), ("Alt", "Space", .typing),
            // shortcuts of macOS and most apps
            ("Cmd", "C", .commonShortcut), ("Win", "C", .commonShortcut), ("Cmd", "Space", .commonShortcut),
            ("Cmd", "D1", .commonShortcut), ("Cmd+Shift", "Z", .commonShortcut), ("Cmd+Shift", "D4", .commonShortcut),
            ("Cmd+Alt", "Space", .commonShortcut), ("Ctrl+Cmd", "F", .commonShortcut), ("Ctrl+Cmd", "Q", .commonShortcut),
            ("Ctrl", "Space", .commonShortcut), ("Ctrl", "A", .commonShortcut), ("Ctrl", "D1", .commonShortcut),
        ]
        for (modifiers, key, expected) in cases {
            XCTAssertEqual(Hotkey.risk(modifiers: modifiers, key: key), expected, "\(modifiers)+\(key)")
        }
    }

    func testTheDefaultHotkeyIsNotRisky() {
        let prefs = Preferences()
        XCTAssertEqual(Hotkey.risk(modifiers: prefs.hotkeyModifiers, key: prefs.hotkeyKey), .none)
    }

    /// These are refused before anything is registered with the system.
    func testRegisterRefusesCombinationsThatCannotBeHotkeys() {
        let manager = HotkeyManager.shared
        XCTAssertFalse(manager.register(modifiers: "", key: "G"), "no modifier")
        XCTAssertFalse(manager.register(modifiers: "Shift", key: "G"), "Shift alone would take capital letters")
        XCTAssertFalse(manager.register(modifiers: "Ctrl+Shift", key: "Tab"), "a key this app does not know")
        manager.unregister()
    }
}
