import AppKit
import Carbon.HIToolbox

/// Hotkey names follow the Windows preferences.json ("Ctrl+Shift" + "G", "D1", "F1", "Space").
enum Hotkey {
    private static let keyTable: [(name: String, code: UInt32)] = [
        ("A", 0), ("S", 1), ("D", 2), ("F", 3), ("H", 4), ("G", 5), ("Z", 6), ("X", 7), ("C", 8), ("V", 9),
        ("B", 11), ("Q", 12), ("W", 13), ("E", 14), ("R", 15), ("Y", 16), ("T", 17), ("O", 31), ("U", 32),
        ("I", 34), ("P", 35), ("L", 37), ("J", 38), ("K", 40), ("N", 45), ("M", 46),
        ("D1", 18), ("D2", 19), ("D3", 20), ("D4", 21), ("D6", 22), ("D5", 23), ("D9", 25), ("D7", 26),
        ("D8", 28), ("D0", 29),
        ("Space", 49),
        ("F1", 122), ("F2", 120), ("F3", 99), ("F4", 118), ("F5", 96), ("F6", 97), ("F7", 98), ("F8", 100),
        ("F9", 101), ("F10", 109), ("F11", 103), ("F12", 111),
    ]

    static func keyCode(for name: String) -> UInt32? {
        keyTable.first { $0.name.caseInsensitiveCompare(name) == .orderedSame }?.code
    }

    static func keyName(for code: UInt16) -> String? {
        keyTable.first { $0.code == UInt32(code) }?.name
    }

    static func modifierString(_ flags: NSEvent.ModifierFlags) -> String {
        var parts: [String] = []
        if flags.contains(.control) { parts.append("Ctrl") }
        if flags.contains(.option) { parts.append("Alt") }
        if flags.contains(.shift) { parts.append("Shift") }
        if flags.contains(.command) { parts.append("Cmd") }
        return parts.joined(separator: "+")
    }

    private static func parts(_ modifiers: String) -> Set<String> {
        Set(modifiers.split(separator: "+").map { $0.trimmingCharacters(in: .whitespaces).lowercased() })
    }

    static func carbonModifiers(_ modifiers: String) -> UInt32 {
        let set = parts(modifiers)
        var result: UInt32 = 0
        if set.contains("ctrl") { result |= UInt32(controlKey) }
        if set.contains("alt") { result |= UInt32(optionKey) }
        if set.contains("shift") { result |= UInt32(shiftKey) }
        if set.contains("cmd") || set.contains("win") { result |= UInt32(cmdKey) }
        return result
    }

    /// "F1" to "F12"
    private static func isFunctionKey(_ name: String) -> Bool {
        name.count >= 2 && name.uppercased().hasPrefix("F") && Int(name.dropFirst()) != nil
    }

    /// A combination that registers fine but takes a key away from typing or from shortcuts used everywhere.
    enum Risk {
        case none
        /// Option (with or without Shift) and a letter, digit or Space types a character.
        case typing
        /// A shortcut of macOS itself or of most apps.
        case commonShortcut
    }

    static func risk(modifiers: String, key: String) -> Risk {
        let mods = parts(modifiers).map { $0 == "win" ? "cmd" : $0 }
        let set = Set(mods)
        let name = key.uppercased()
        let isFunctionKey = Hotkey.isFunctionKey(name)
        let isDigit = name.count == 2 && name.hasPrefix("D") && name.last!.isNumber

        if isFunctionKey { return .none }
        // ⌥G is ©, ⌥⇧G is ˝, ⌥Space a non-breaking space
        if set == ["alt"] || set == ["alt", "shift"] { return .typing }

        let common: Bool
        switch set {
        case ["cmd"]:
            common = true // ⌘C, ⌘V, ⌘Q, ⌘W, ⌘Space, ⌘1…: nearly every one is taken
        case ["cmd", "shift"]:
            common = ["Z", "N", "T", "S", "P", "A", "G", "D3", "D4", "D5"].contains(name)
        case ["cmd", "alt"]:
            common = ["D", "H", "M", "V", "W", "I", "SPACE"].contains(name)
        case ["cmd", "ctrl"]:
            common = ["F", "Q", "D", "SPACE"].contains(name)
        case ["ctrl"]:
            // ⌃Space switches the input source; the letters move and delete in every text field
            common = name == "SPACE" || isDigit
                || ["A", "E", "K", "D", "F", "B", "N", "P", "H", "T", "O", "V", "Y"].contains(name)
        default:
            common = false
        }
        return common ? .commonShortcut : .none
    }

    /// What a key pressed in the hotkey box of the preferences means.
    enum Pressed: Equatable {
        /// Esc: leave the box as it was.
        case cancel
        case combination(modifiers: String, key: String)
        /// No Ctrl, Option or Cmd with it: Shift+G alone would be typing a capital G.
        case needsModifier
        /// fn (🌐) was the only key held with it. A global hotkey can't have fn in it, and macOS keeps
        /// fn+Q, fn+F and others for itself.
        case fnIsNotAModifier
        /// A key the hotkey can't be (Tab, the arrows, punctuation).
        case unsupportedKey
    }

    static func pressed(keyCode: UInt16, flags: NSEvent.ModifierFlags) -> Pressed {
        if keyCode == 53 { return .cancel } // Esc
        guard let name = keyName(for: keyCode) else { return .unsupportedKey }
        guard !flags.intersection([.control, .option, .command]).isEmpty else {
            // F1-F12 come with .function whether fn is held or not, so it says nothing there
            return flags.contains(.function) && !isFunctionKey(name) ? .fnIsNotAModifier : .needsModifier
        }
        return .combination(modifiers: modifierString(flags), key: name)
    }

    /// On a Mac's own keyboard F1-F12 are brightness, volume and so on unless fn is held with them, or
    /// "Use F1, F2, etc. keys as standard function keys" is turned on in the keyboard settings.
    static var functionKeysNeedFn: Bool {
        let global = UserDefaults.standard.persistentDomain(forName: UserDefaults.globalDomain)
        return (global?["com.apple.keyboard.fnState"] as? Bool) != true
    }

    /// The line under the hotkey box while it waits for a combination: what to press, or, after a key
    /// that was not taken (`rejected`), why nothing happened.
    static func recordingHint(after rejected: Pressed?, language: String, functionKeysNeedFn: Bool) -> String {
        switch rejected {
        case .needsModifier?:
            return L("글자나 숫자만으로는 단축키가 되지 않습니다.\n⌃ Control, ⌥ Option, ⌘ Command 중 하나 이상과 함께 누르세요.",
                     "A key on its own can't be the hotkey.\nHold at least one of ⌃ Control, ⌥ Option, ⌘ Command with it.",
                     language: language)
        case .fnIsNotAModifier?:
            return L("fn(🌐) 키는 단축키에 쓸 수 없습니다.\n⌃ Control, ⌥ Option, ⌘ Command 중 하나 이상과 함께 누르세요.",
                     "The fn (🌐) key can't be part of the hotkey.\nHold at least one of ⌃ Control, ⌥ Option, ⌘ Command with the key.",
                     language: language)
        case .unsupportedKey?:
            return L("이 키는 단축키로 쓸 수 없습니다.\n글자, 숫자, Space, F1~F12 중에서 고르세요.",
                     "This key can't be used in the hotkey.\nUse a letter, a digit, Space or F1–F12.",
                     language: language)
        default:
            let hint = L("⌃ Control, ⌥ Option, ⌘ Command 중 하나 이상과 함께 누르세요. Esc를 누르면 취소됩니다.",
                         "Hold at least one of ⌃ Control, ⌥ Option, ⌘ Command with the key. Esc cancels.",
                         language: language)
            guard functionKeysNeedFn else { return hint }
            return hint + "\n" + L("F1~F12를 쓸 때는 fn 키도 함께 누르세요. fn은 단축키에 포함되지 않습니다.",
                                   "For F1–F12, hold fn as well. fn itself is not part of the hotkey.",
                                   language: language)
        }
    }

    /// "Ctrl+Shift" + "G" -> "⌃⇧G"
    static func format(modifiers: String, key: String) -> String {
        let set = parts(modifiers)
        var text = ""
        if set.contains("ctrl") { text += "⌃" }
        if set.contains("alt") { text += "⌥" }
        if set.contains("shift") { text += "⇧" }
        if set.contains("cmd") || set.contains("win") { text += "⌘" }
        let isDigit = key.count == 2 && key.hasPrefix("D") && key.last!.isNumber
        return text + (isDigit ? String(key.last!) : key)
    }
}

final class HotkeyManager {
    static let shared = HotkeyManager()

    var onPressed: () -> Void = {}
    private var hotKeyRef: EventHotKeyRef?
    private var handlerInstalled = false

    /// Registers the global hotkey, replacing any previous one. Returns false if it could not be registered
    /// (unknown key, or no modifier other than Shift).
    @discardableResult
    func register(modifiers: String, key: String) -> Bool {
        unregister()
        let mods = Hotkey.carbonModifiers(modifiers)
        // Shift alone would take a plain capital letter away from every app.
        guard mods & ~UInt32(shiftKey) != 0, let code = Hotkey.keyCode(for: key) else { return false }

        if !handlerInstalled {
            var spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
            InstallEventHandler(GetApplicationEventTarget(), { _, _, _ -> OSStatus in
                DispatchQueue.main.async { HotkeyManager.shared.onPressed() }
                return noErr
            }, 1, &spec, nil, nil)
            handlerInstalled = true
        }

        let id = EventHotKeyID(signature: OSType(0x4752_5041), id: 1) // "GRPA"
        let status = RegisterEventHotKey(code, mods, id, GetApplicationEventTarget(), 0, &hotKeyRef)
        return status == noErr
    }

    func unregister() {
        if let hotKeyRef {
            UnregisterEventHotKey(hotKeyRef)
        }
        hotKeyRef = nil
    }
}
