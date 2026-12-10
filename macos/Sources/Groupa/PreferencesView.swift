import SwiftUI

struct PreferencesView: View {
    @State var prefs: Preferences
    let onSave: (Preferences) -> Void
    let onCancel: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Grid(alignment: .leading, horizontalSpacing: 16, verticalSpacing: 12) {
                GridRow {
                    Text(L("테마", "Theme"))
                    Dropdown(selection: $prefs.theme, options: [
                        ("system", L("시스템 설정", "System")),
                        ("dark", L("다크", "Dark")),
                        ("light", L("라이트", "Light")),
                    ])
                }
                GridRow {
                    Text(L("언어", "Language"))
                    Dropdown(selection: $prefs.language, options: [
                        ("system", L("시스템 설정", "System")),
                        ("ko", "한국어"),
                        ("en", "English"),
                    ])
                }
            }

            Divider()

            Toggle(L("글로벌 단축키", "Global Hotkey"), isOn: $prefs.hotkeyEnabled)

            if prefs.hotkeyEnabled {
                Grid(alignment: .leading, horizontalSpacing: 16, verticalSpacing: 12) {
                    GridRow {
                        Text(L("단축키", "Hotkey"))
                        HotkeyRecorder(modifiers: $prefs.hotkeyModifiers, key: $prefs.hotkeyKey)
                    }
                    GridRow {
                        Text(L("팝업 위치", "Popup position"))
                        Dropdown(selection: $prefs.popupPosition, options: [
                            ("taskbar", L("메뉴 막대 아이콘 아래", "Below menu bar icon")),
                            ("cursor", L("마우스 커서 위치", "At mouse cursor")),
                        ])
                    }
                }
            }

            Divider()

            Toggle(L("업데이트 자동 확인", "Check for updates automatically"), isOn: $prefs.updateCheckEnabled)

            HStack {
                Text("Groupa v" + UpdateChecker.currentVersion)
                    .font(.caption)
                    .foregroundStyle(.secondary)
                Spacer()
                Button(L("저장", "Save")) { onSave(prefs) }
                    .keyboardShortcut(.defaultAction)
                Button(L("취소", "Cancel"), action: onCancel)
                    .keyboardShortcut(.cancelAction)
            }
            .padding(.top, 6)
        }
        .padding(.horizontal, 24)
        .padding(.vertical, 20)
        .frame(width: 380)
    }
}

/// Click, then press a key combination (at least one modifier). Esc cancels.
private struct HotkeyRecorder: View {
    @Binding var modifiers: String
    @Binding var key: String

    @State private var isRecording = false
    @State private var monitor: Any?

    var body: some View {
        Button {
            isRecording ? stop() : start()
        } label: {
            Text(isRecording
                 ? L("원하는 키 조합을 누르세요", "Press the desired key combination")
                 : Hotkey.format(modifiers: modifiers, key: key))
                .frame(maxWidth: .infinity)
        }
        .onDisappear(perform: stop)
    }

    private func start() {
        // The current global hotkey would swallow its own combination while recording.
        HotkeyManager.shared.unregister()
        isRecording = true
        monitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { event in
            if event.keyCode == 53 { // Esc
                stop()
                return nil
            }
            let mods = Hotkey.modifierString(event.modifierFlags)
            guard !mods.isEmpty, let name = Hotkey.keyName(for: event.keyCode) else { return nil }
            modifiers = mods
            key = name
            stop()
            return nil
        }
    }

    private func stop() {
        if let monitor {
            NSEvent.removeMonitor(monitor)
        }
        monitor = nil
        isRecording = false
    }
}
