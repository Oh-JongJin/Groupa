import AppKit

enum Lang {
    /// "ko" / "en" from preferences, or nil to follow the system.
    static var forced: String?

    /// The languages of this Mac, most wanted first (replaced in tests).
    static var system: () -> [String] = { Locale.preferredLanguages }

    static var isKorean: Bool {
        isKorean(forced)
    }

    /// For a language as preferences.json names it ("system", "ko", "en"), whatever the app shows now.
    static func isKorean(_ language: String?) -> Bool {
        let chosen = language == "system" ? nil : language
        return (chosen ?? system().first ?? "en").hasPrefix("ko")
    }
}

func L(_ ko: String, _ en: String) -> String {
    Lang.isKorean ? ko : en
}

/// The text in a given language: the preferences window shows the language picked in it before it is saved.
func L(_ ko: String, _ en: String, language: String) -> String {
    Lang.isKorean(language) ? ko : en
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

    /// `language`: for the preferences window, which may be showing another language than the app.
    static func error(_ message: String, language: String? = nil) {
        let korean = language == nil ? Lang.isKorean : Lang.isKorean(language)
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = korean ? "오류" : "Error"
        alert.informativeText = message
        alert.addButton(withTitle: korean ? "확인" : "OK")
        alert.runModal()
    }
}
