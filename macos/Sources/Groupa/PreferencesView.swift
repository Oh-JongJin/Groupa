import SwiftUI

struct PreferencesView: View {
    @State var prefs: Preferences
    /// macOS keeps this one (Login Items), not preferences.json.
    @State var openAtLogin: Bool
    /// The saved hotkey ("Ctrl+Shift+G") if it could not be registered.
    let failedHotkey: String?
    let onSave: (Preferences, Bool) -> Void
    let onCancel: () -> Void
    /// Opens the release page of a newer version (as the popup's update row does).
    let onOpenUpdate: (UpdateChecker.Release) -> Void
    /// Another language was picked (not saved yet): what is outside this view, the window's title, follows.
    var onLanguageChange: (String) -> Void = { _ in }

    /// A newer release, from the last check (automatic or "Check now").
    @State private var update = UpdateChecker.shared.available
    @State private var checkingUpdate = false
    @State private var updateStatus: UpdateStatus?
    /// The hotkey box is waiting for a combination: its own hint stands where the notes on the current one do.
    @State private var recordingHotkey = false

    /// What the last "Check now" found. Kept as this and not as its sentence, which depends on the language.
    private enum UpdateStatus {
        case available(String), latest, failed
    }

    /// The window speaks the language picked in it, saved or not. The rest of the app changes on Save.
    private func T(_ ko: String, _ en: String) -> String {
        L(ko, en, language: prefs.language)
    }

    private var language: Binding<String> {
        Binding(get: { prefs.language }, set: { picked in
            prefs.language = picked
            onLanguageChange(picked)
        })
    }

    private var showsHotkeyProblem: Bool {
        failedHotkey == prefs.hotkeyModifiers + "+" + prefs.hotkeyKey
    }

    /// Why the hotkey in the box is a poor choice, if it is one. It can still be saved.
    private var hotkeyRiskText: String? {
        let text = Hotkey.format(modifiers: prefs.hotkeyModifiers, key: prefs.hotkeyKey)
        switch Hotkey.risk(modifiers: prefs.hotkeyModifiers, key: prefs.hotkeyKey) {
        case .none:
            return nil
        case .typing:
            return String(format: T("이 조합(%@)은 특수 문자 입력에 쓰입니다.\n등록하면 모든 앱에서 이 입력이 막힙니다.",
                                    "%@ types a character.\nAs a hotkey it stops doing that in every app."), text)
        case .commonShortcut:
            return String(format: T("이 조합(%@)은 macOS와 다른 앱에서 널리 쓰는 단축키입니다.\n등록하면 Groupa가 켜져 있는 동안 원래 기능을 쓸 수 없습니다.",
                                    "%@ is a shortcut of macOS or of most apps.\nAs a hotkey it stops working there while Groupa runs."), text)
        }
    }

    /// "Check now", "Checking…", or, once a newer release is known, "Download vX.Y.Z".
    private var updateButtonTitle: String {
        if checkingUpdate { return T("확인 중…", "Checking…") }
        if let update { return String(format: T("새 버전 v%@ 내려받기", "Download v%@"), update.version) }
        return T("업데이트 확인", "Check now")
    }

    private var updateToggle: some View {
        Toggle(T("업데이트 자동 확인", "Check for updates automatically"), isOn: $prefs.updateCheckEnabled)
            .fixedSize()
    }

    private var updateButton: some View {
        Button(action: checkOrOpenUpdate) {
            Text(updateButtonTitle)
                // Same accent as the popup's update row once there is something to get
                .foregroundStyle(update != nil && !checkingUpdate ? Color.accentColor : Color.primary)
        }
        .disabled(checkingUpdate)
    }

    private func checkOrOpenUpdate() {
        if let update {
            onOpenUpdate(update)
            return
        }
        checkingUpdate = true
        updateStatus = nil
        UpdateChecker.shared.checkNow { answered in
            checkingUpdate = false
            update = UpdateChecker.shared.available
            if let update {
                updateStatus = .available(update.version)
            } else {
                updateStatus = answered ? .latest : .failed
            }
        }
    }

    private var updateStatusText: String? {
        switch updateStatus {
        case nil:
            return nil
        case .available(let version)?:
            return String(format: T("새 버전(v%@)이 있습니다. 버튼을 누르면 릴리스 페이지가 열립니다.",
                                    "A new version (v%@) is available. Click the button to open the release page."),
                          version)
        case .latest?:
            return T("최신 버전을 사용하고 있습니다.", "You're using the latest version.")
        case .failed?:
            return T("업데이트를 확인하지 못했습니다. 인터넷 연결을 확인하고 잠시 후 다시 시도해 주세요.",
                     "Could not check for updates. Check your internet connection and try again later.")
        }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Grid(alignment: .leading, horizontalSpacing: 16, verticalSpacing: 12) {
                GridRow {
                    Text(T("테마", "Theme"))
                    Dropdown(selection: $prefs.theme, options: [
                        ("system", T("시스템 설정", "System")),
                        ("dark", T("다크", "Dark")),
                        ("light", T("라이트", "Light")),
                    ])
                }
                GridRow {
                    Text(T("언어", "Language"))
                    Dropdown(selection: language, options: [
                        ("system", T("시스템 설정", "System")),
                        ("ko", "한국어"),
                        ("en", "English"),
                    ])
                }
            }

            Divider()

            Toggle(T("로그인 시 열기", "Open at Login"), isOn: $openAtLogin)
                .help(T("Mac에 로그인하면 Groupa가 메뉴 막대에 바로 나타납니다.",
                        "Groupa appears in the menu bar as soon as you log in."))

            Toggle(T("글로벌 단축키", "Global Hotkey"), isOn: $prefs.hotkeyEnabled)

            if prefs.hotkeyEnabled {
                Grid(alignment: .leading, horizontalSpacing: 16, verticalSpacing: 12) {
                    GridRow(alignment: .firstTextBaseline) {
                        Text(T("단축키", "Hotkey"))
                        VStack(alignment: .leading, spacing: 6) {
                            HotkeyRecorder(modifiers: $prefs.hotkeyModifiers, key: $prefs.hotkeyKey,
                                           isRecording: $recordingHotkey, language: prefs.language)
                            if recordingHotkey {
                                // (the recorder says what to press)
                            } else if showsHotkeyProblem {
                                // Right under the hotkey box so it is clear which setting it means
                                Text(T("이 조합은 단축키로 쓸 수 없습니다.\n단축키 칸을 눌러 다른 조합을 입력하세요.",
                                       "This combination can't be used as a hotkey.\nClick the hotkey box and press another one."))
                                    .font(.caption)
                                    .foregroundStyle(.red)
                                    .fixedSize(horizontal: false, vertical: true)
                            } else if let hotkeyRiskText {
                                Label(hotkeyRiskText, systemImage: "exclamationmark.triangle.fill")
                                    .font(.caption)
                                    .foregroundStyle(.orange)
                                    .fixedSize(horizontal: false, vertical: true)
                            }
                        }
                    }
                    GridRow {
                        Text(T("팝업 위치", "Popup position"))
                        Dropdown(selection: $prefs.popupPosition, options: [
                            ("taskbar", T("메뉴 막대 아이콘 아래", "Below menu bar icon")),
                            ("cursor", T("마우스 커서 위치", "At mouse cursor")),
                        ])
                    }
                }
            }

            Divider()

            VStack(alignment: .leading, spacing: 6) {
                // Side by side when both fit on one line (Korean), else the button goes below (English)
                ViewThatFits(in: .horizontal) {
                    HStack {
                        updateToggle
                        Spacer(minLength: 12)
                        updateButton
                    }
                    VStack(alignment: .leading, spacing: 8) {
                        updateToggle
                        updateButton
                    }
                }
                if let updateStatusText {
                    Text(updateStatusText)
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .fixedSize(horizontal: false, vertical: true)
                }
            }

            HStack {
                Text("Groupa v" + UpdateChecker.currentVersion)
                    .font(.caption)
                    .foregroundStyle(.secondary)
                Spacer()
                Button(T("저장", "Save")) { onSave(prefs, openAtLogin) }
                    .keyboardShortcut(.defaultAction)
                Button(T("취소", "Cancel"), action: onCancel)
                    .keyboardShortcut(.cancelAction)
            }
            .padding(.top, 6)
        }
        .padding(.horizontal, 24)
        .padding(.vertical, 20)
        .frame(width: 380)
    }
}

/// Click, then press a key combination (with Ctrl, Option or Cmd). Esc cancels. While it waits it says
/// what to press, and after a key it did not take, why.
private struct HotkeyRecorder: View {
    @Binding var modifiers: String
    @Binding var key: String
    @Binding var isRecording: Bool
    /// The language the preferences window is showing.
    let language: String

    @State private var monitor: Any?
    /// The last key pressed was not taken, for this reason.
    @State private var rejected: Hotkey.Pressed?

    var body: some View {
        VStack(alignment: .leading, spacing: 6) {
            Button {
                isRecording ? stop() : start()
            } label: {
                Text(isRecording
                     ? L("원하는 키 조합을 누르세요", "Press the desired key combination", language: language)
                     : Hotkey.format(modifiers: modifiers, key: key))
                    .frame(maxWidth: .infinity)
            }
            if isRecording {
                Text(Hotkey.recordingHint(after: rejected, language: language,
                                          functionKeysNeedFn: Hotkey.functionKeysNeedFn))
                    .font(.caption)
                    .foregroundStyle(rejected == nil ? Color.secondary : Color.red)
                    .fixedSize(horizontal: false, vertical: true)
            }
        }
        .onDisappear(perform: stop)
    }

    private func start() {
        // The current global hotkey would swallow its own combination while recording.
        HotkeyManager.shared.unregister()
        rejected = nil
        isRecording = true
        monitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { event in
            switch Hotkey.pressed(keyCode: event.keyCode, flags: event.modifierFlags) {
            case .cancel:
                stop()
            case .combination(let mods, let name):
                modifiers = mods
                key = name
                stop()
            case let other:
                // Not taken: the hint under the box says why, instead of nothing happening
                rejected = other
            }
            return nil
        }
    }

    private func stop() {
        if let monitor {
            NSEvent.removeMonitor(monitor)
        }
        monitor = nil
        isRecording = false
        rejected = nil
    }
}
