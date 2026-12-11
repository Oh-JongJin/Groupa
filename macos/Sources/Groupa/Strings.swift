import AppKit

enum Lang {
    /// "ko" / "en" from preferences, or nil to follow the system.
    static var forced: String?

    static var isKorean: Bool {
        (forced ?? Locale.preferredLanguages.first ?? "en").hasPrefix("ko")
    }
}

func L(_ ko: String, _ en: String) -> String {
    Lang.isKorean ? ko : en
}

enum Dialogs {
    /// Text prompt. Returns nil when cancelled.
    static func prompt(title: String, message: String, initial: String) -> String? {
        let alert = NSAlert()
        alert.messageText = title
        alert.informativeText = message
        alert.addButton(withTitle: L("확인", "OK"))
        alert.addButton(withTitle: L("취소", "Cancel"))

        let field = NSTextField(frame: NSRect(x: 0, y: 0, width: 300, height: 24))
        field.stringValue = initial
        alert.accessoryView = field
        alert.window.initialFirstResponder = field

        return alert.runModal() == .alertFirstButtonReturn ? field.stringValue : nil
    }

    static func confirm(_ message: String) -> Bool {
        let alert = NSAlert()
        alert.messageText = message
        alert.addButton(withTitle: L("예", "Yes"))
        alert.addButton(withTitle: L("아니요", "No"))
        return alert.runModal() == .alertFirstButtonReturn
    }

    static func warning(_ title: String, _ message: String) {
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = title
        alert.informativeText = message
        alert.addButton(withTitle: L("확인", "OK"))
        alert.runModal()
    }

    static func error(_ message: String) {
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = L("오류", "Error")
        alert.informativeText = message
        alert.addButton(withTitle: L("확인", "OK"))
        alert.runModal()
    }
}
