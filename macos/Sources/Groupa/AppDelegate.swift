import AppKit
import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate, NSPopoverDelegate, NSWindowDelegate {
    private var statusItem: NSStatusItem!
    private let popover = NSPopover()
    private let model = PopupModel()
    private var prefs = ConfigStore.loadPreferences()

    private var popupKeyMonitor: Any?
    private var editorKeyMonitor: Any?
    /// Invisible window the popover hangs from when it opens at the mouse cursor.
    private var cursorAnchor: NSWindow?
    /// The app that was in front when the popup opened.
    private var appBeforePopup: NSRunningApplication?
    /// Set when the popup is dismissed with nothing chosen (Esc, hotkey or icon again).
    private var returnFocusOnClose = false
    /// The popup's way in and out (see PopupMotion).
    private let motion = PopoverMotion()

    private var editorWindow: NSWindow?
    private var editorModel: EditorModel?
    private var preferencesWindow: NSWindow?
    private var updateTimer: Timer?
    /// The hotkey is enabled but could not be registered.
    private var hotkeyFailed = false
    /// What main.swift found about other copies of Groupa; carried out before anything is set up.
    var launchPlan = Installer.Plan.run

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.mainMenu = makeMainMenu()

        if launchPlan == .run {
            start()
            return
        }
        // May ask (in the user's language and theme) and may exit: before the menu bar icon and the hotkey.
        // Once launching is over, so the question is asked in the same state as every other window of
        // the app (and the state it was tested in).
        DispatchQueue.main.async { [self] in
            applyAppearance()
            Installer.carryOut(launchPlan)
            start()
        }
    }

    private func start() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        if let button = statusItem.button {
            button.image = NSImage(systemSymbolName: "square.grid.2x2.fill", accessibilityDescription: "Groupa")
            button.target = self
            button.action = #selector(statusItemClicked)
            button.sendAction(on: [.leftMouseUp, .rightMouseUp])
        }

        let host = NSHostingController(rootView: PopupView(model: model))
        host.sizingOptions = .preferredContentSize
        popover.contentViewController = host
        popover.behavior = .transient
        popover.delegate = self

        model.onClose = { [weak self] in self?.popover.performClose(nil) }
        model.onOpenEditor = { [weak self] index in self?.openEditor(groupIndex: index) }
        model.onOpenPreferences = { [weak self] in self?.openPreferences() }
        HotkeyManager.shared.onPressed = { [weak self] in self?.hotkeyPressed() }

        // Updates: only announced here; the row in the popup opens the release page.
        model.onOpenUpdate = { [weak self] release in
            self?.popover.performClose(nil)
            NSWorkspace.shared.open(release.url)
        }
        UpdateChecker.shared.onChange = { [weak self] in self?.refreshUpdate() }
        // The app stays in the menu bar for days, so don't rely on the popup being opened.
        updateTimer = Timer.scheduledTimer(withTimeInterval: 6 * 60 * 60, repeats: true) { [weak self] _ in
            self?.checkForUpdate()
        }

        applyPreferences()
        LoginItem.restoreAfterUpdate()
        handleDebugArguments()
    }

    /// Opening the app again (Finder, Spotlight) while it is running shows the popup.
    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        guard statusItem != nil else { return true } // still asking about another copy
        if restartIfReplaced() { return true }
        if !flag { showPopover(atCursor: false) }
        return true
    }

    /// The app was replaced in Finder while this one kept running, and the user opens it: macOS hands
    /// that to this process, which would go on as the old version. Start the one on disk instead.
    private func restartIfReplaced() -> Bool {
        guard editorModel?.hasUnsavedChanges != true, // quitting would stop to ask; the new one would not wait
              let bundleID = Bundle.main.bundleIdentifier,
              let onDisk = Installer.copy(at: Bundle.main.bundleURL, bundleID: bundleID),
              UpdateChecker.isNewer(onDisk.version, than: UpdateChecker.currentVersion),
              Installer.relaunch(onDisk.url) else { return false }
        NSApp.terminate(nil)
        return true
    }

    private func handleDebugArguments() {
        let args = CommandLine.arguments
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.5) { [weak self] in
            if args.contains("--show") { self?.showPopover(atCursor: false) }
            if args.contains("--show-at-cursor") { self?.showPopover(atCursor: true) }
            if args.contains("--settings") { self?.openEditor(groupIndex: 0) }
            if args.contains("--preferences") { self?.openPreferences() }
        }
    }

    // MARK: - Preferences

    /// Applies theme, language and hotkey to the running app.
    func applyPreferences() {
        applyAppearance()
        registerHotkey()

        refreshUpdate()
        checkForUpdate()
    }

    private func applyAppearance() {
        switch prefs.theme {
        case "dark": NSApp.appearance = NSAppearance(named: .darkAqua)
        case "light": NSApp.appearance = NSAppearance(named: .aqua)
        default: NSApp.appearance = nil
        }

        Lang.forced = prefs.language == "system" ? nil : prefs.language
    }

    // MARK: - Hotkey

    /// Unlike Windows, macOS does not refuse a combination another app has registered too (tested: the
    /// later registration gets the key). Registering fails for a combination that can't be a hotkey here:
    /// no modifier, or a key name from preferences.json this app doesn't know (e.g. "Tab" set on Windows).
    /// That doesn't fix itself, so there is no retry; the popup row and the tooltip say so instead.
    private func registerHotkey() {
        if prefs.hotkeyEnabled {
            hotkeyFailed = !HotkeyManager.shared.register(modifiers: prefs.hotkeyModifiers, key: prefs.hotkeyKey)
            if hotkeyFailed {
                NSLog("Groupa: could not register hotkey %@+%@", prefs.hotkeyModifiers, prefs.hotkeyKey)
            }
        } else {
            hotkeyFailed = false
            HotkeyManager.shared.unregister()
        }
        refreshHotkeyStatus()
    }

    /// The popup row and the menu bar icon's tooltip say when the hotkey is not working.
    private func refreshHotkeyStatus() {
        let text = Hotkey.format(modifiers: prefs.hotkeyModifiers, key: prefs.hotkeyKey)
        if prefs.hotkeyEnabled && hotkeyFailed {
            let problem = String(format: L("단축키 %@ 등록 실패", "Hotkey %@ not registered"), text)
            model.hotkeyProblem = problem
            statusItem.button?.toolTip = "Groupa - " + problem
        } else {
            model.hotkeyProblem = nil
            statusItem.button?.toolTip = prefs.hotkeyEnabled ? "Groupa (\(text))" : "Groupa"
        }
    }

    // MARK: - Updates

    /// Shows or hides the update row from the cached result of the last check.
    private func refreshUpdate() {
        model.update = prefs.updateCheckEnabled ? UpdateChecker.shared.available : nil
    }

    private func checkForUpdate() {
        if prefs.updateCheckEnabled {
            UpdateChecker.shared.checkIfDue()
        }
    }

    // MARK: - Status item

    @objc private func statusItemClicked() {
        if NSApp.currentEvent?.type == .rightMouseUp {
            popover.performClose(nil)
            let menu = NSMenu()
            menu.addItem(withTitle: L("그룹 설정", "Group Settings"), action: #selector(menuOpenEditor), keyEquivalent: "").target = self
            menu.addItem(withTitle: L("환경 설정", "Preferences"), action: #selector(menuOpenPreferences), keyEquivalent: ",").target = self
            menu.addItem(.separator())
            menu.addItem(withTitle: L("종료", "Quit"), action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
            statusItem.menu = menu
            statusItem.button?.performClick(nil)
            statusItem.menu = nil
        } else if popover.isShown {
            dismissPopover()
        } else {
            showPopover(atCursor: false)
        }
    }

    @objc private func menuOpenEditor() { openEditor(groupIndex: model.groupIndex) }
    @objc private func menuOpenPreferences() { openPreferences() }

    private func hotkeyPressed() {
        if popover.isShown {
            dismissPopover()
        } else {
            showPopover(atCursor: prefs.popupPosition == "cursor")
        }
    }

    // MARK: - Popup

    /// Closes the popup with nothing chosen, giving the keyboard back to the app that had it. Without
    /// this Groupa stays the active app with no window, and typing goes nowhere until a click.
    private func dismissPopover() {
        guard popover.isShown else { return }
        returnFocusOnClose = true
        // Without the system's fade: popoverDidClose, where the keyboard is handed back, would otherwise
        // arrive only after that animation, at times more than a second later. (The popup's own way out,
        // when it has one, is short: see popoverShouldClose.)
        let animates = popover.animates
        popover.animates = false
        popover.performClose(nil)
        popover.animates = animates
    }

    /// Makes the app that was in front before the popup the active one again.
    private func returnFocus() {
        // Not when a Groupa window is up: that one keeps the keyboard.
        let hasWindow = NSApp.windows.contains { $0.isVisible && $0.canBecomeKey }
        guard NSApp.isActive, !hasWindow else { return }
        if let app = appBeforePopup, !app.isTerminated {
            // macOS 14+ wants the active app to yield before another one's activate() is honoured.
            if #available(macOS 14.0, *) {
                NSApp.yieldActivation(to: app)
            }
            app.activate()
        } else {
            NSApp.deactivate()
        }
    }

    private func showPopover(atCursor: Bool) {
        guard !popover.isShown else { return }
        let front = NSWorkspace.shared.frontmostApplication
        appBeforePopup = front?.processIdentifier == ProcessInfo.processInfo.processIdentifier ? nil : front
        returnFocusOnClose = false
        model.reload() // pick up edits made to config.json
        refreshUpdate()
        checkForUpdate()
        // The menu bar can have a different appearance from the app; follow the app's theme.
        popover.appearance = NSApp.effectiveAppearance
        // The popup's own motion, or (with "Reduce motion" on) the system's fade as before
        let moves = PopupMotion.isAllowed
        popover.animates = !moves
        NSApp.activate(ignoringOtherApps: true)

        if atCursor {
            let mouse = NSEvent.mouseLocation
            // One window, kept and moved: a popover whose last anchor window is gone closes itself
            // half a second after it is next shown at the menu bar icon.
            let anchor = cursorAnchor ?? {
                let window = NSWindow(
                    contentRect: NSRect(x: 0, y: 0, width: 1, height: 1),
                    styleMask: .borderless, backing: .buffered, defer: false)
                window.isOpaque = false
                window.backgroundColor = .clear
                window.level = .popUpMenu
                window.isReleasedWhenClosed = false
                window.ignoresMouseEvents = true
                return window
            }()
            anchor.setFrameOrigin(mouse)
            anchor.orderFront(nil)
            cursorAnchor = anchor
            if let view = anchor.contentView {
                popover.show(relativeTo: view.bounds, of: view, preferredEdge: .minY)
                if moves { startShowMotion(hangingFrom: view) }
            }
        } else if let button = statusItem.button {
            popover.show(relativeTo: button.bounds, of: button, preferredEdge: .minY)
            if moves { startShowMotion(hangingFrom: button) }
        }
        popover.contentViewController?.view.window?.makeKey()
        focusSearchField()
    }

    /// The popover is on screen and in its place: from here on only what is seen moves.
    private func startShowMotion(hangingFrom anchor: NSView) {
        guard popover.isShown, let window = popover.contentViewController?.view.window,
              let anchorWindow = anchor.window else { return }
        // Normally below what it hangs from; above it when there was no room below
        let anchorOnScreen = anchorWindow.convertToScreen(anchor.convert(anchor.bounds, to: nil))
        motion.show(window, hangsFromAbove: anchorOnScreen.midY >= window.frame.midY)
    }

    /// Every way the popup closes comes through here (Esc, a click elsewhere, an app opened, another
    /// window of Groupa): it goes on its way out first and is closed at the end of it.
    func popoverShouldClose(_ popover: NSPopover) -> Bool {
        !motion.hide { [weak self] in self?.popover.close() }
    }

    /// Typing in the popup goes to its search field. True when the field had to be given the focus.
    @discardableResult
    private func focusSearchField() -> Bool {
        guard let field = model.searchField, let window = field.window else { return false }
        if let editor = field.currentEditor(), window.firstResponder === editor { return false }
        return window.makeFirstResponder(field)
    }

    func popoverDidShow(_ notification: Notification) {
        focusSearchField()
        guard popupKeyMonitor == nil else { return }
        popupKeyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self else { return event }
            return self.handlePopupKey(event) ? nil : event
        }
    }

    func popoverDidClose(_ notification: Notification) {
        if let popupKeyMonitor {
            NSEvent.removeMonitor(popupKeyMonitor)
        }
        popupKeyMonitor = nil
        motion.reset()
        cursorAnchor?.orderOut(nil)
        model.endDrag() // a drag released outside the list still keeps its new order

        if returnFocusOnClose {
            returnFocusOnClose = false
            returnFocus()
        }
    }

    /// The key labelled Z on this keyboard layout. With an input source that has no Latin letters
    /// (Korean gives "ㅋ" here) the character can't tell, so the Z position of a US keyboard counts.
    private func isUndoKey(_ event: NSEvent) -> Bool {
        let char = event.charactersIgnoringModifiers?.lowercased() ?? ""
        if char == "z" { return true }
        let isLatin = char.unicodeScalars.allSatisfy { $0.isASCII }
        return !isLatin && event.keyCode == 6
    }

    /// Mirrors the Windows popup: Up/Down, Enter, 1-9, Left/Right and Ctrl+Tab, Ctrl/Cmd+Z, Esc.
    private func handlePopupKey(_ event: NSEvent) -> Bool {
        // On its way out the popup is as good as closed: its keys do nothing any more, and those for
        // another window of Groupa (opened from the popup) are that window's.
        if motion.isHiding {
            return event.window === popover.contentViewController?.view.window
        }
        let mods = event.modifierFlags.intersection([.command, .control, .option, .shift])

        if (mods == .command || mods == .control), isUndoKey(event) {
            model.undoDelete()
            return true
        }
        if mods == .command, event.charactersIgnoringModifiers == "," {
            openPreferences()
            return true
        }
        if event.keyCode == 48, mods.contains(.control) { // Tab
            model.switchGroup(mods.contains(.shift) ? -1 : 1)
            return true
        }

        // Whatever is not a shortcut below is typing, and goes to the search field
        focusSearchField()
        guard mods.isEmpty else { return false }
        let typing = !model.query.isEmpty

        switch event.keyCode {
        case 125: model.moveSelection(1); return true
        case 126: model.moveSelection(-1); return true
        // ←/→ move between the footer's two buttons when one is highlighted, else switch groups.
        // With text typed they move the caret in it.
        case 123, 124:
            if typing && model.footerSelection == nil { return false }
            let delta = event.keyCode == 123 ? -1 : 1
            if !model.moveWithinFooterRow(delta) { model.switchGroup(delta) }
            return true
        case 36, 76: model.launchSelection(); return true
        case 53:
            // Esc first gives the full list back, then closes
            if typing { model.query = "" } else { dismissPopover() }
            return true
        default: break
        }

        // 1-9 open an app directly; once something is typed, digits are part of the search
        if !typing, let chars = event.charactersIgnoringModifiers, let digit = Int(chars), (1...9).contains(digit) {
            model.launch(digit - 1)
            return true
        }
        return false
    }

    // MARK: - Group settings window

    private func openEditor(groupIndex: Int) {
        popover.performClose(nil)
        if let editorWindow {
            present(editorWindow)
            return
        }

        let editorModel: EditorModel
        do {
            editorModel = try EditorModel(groupIndex: groupIndex)
        } catch {
            // Only opened again after the user chose to start over (the unreadable file is kept).
            if offerToStartOver(after: error) { openEditor(groupIndex: 0) }
            return
        }
        let view = EditorView(model: editorModel) { [weak self] in self?.editorWindow?.close() }
        let window = NSWindow(contentViewController: NSHostingController(rootView: view))
        window.title = L("그룹 설정", "Group Settings")
        window.styleMask = [.titled, .closable, .miniaturizable, .resizable]
        window.setContentSize(NSSize(width: 520, height: 580))
        window.minSize = NSSize(width: 400, height: 380)
        window.isReleasedWhenClosed = false
        window.delegate = self
        window.center()

        self.editorModel = editorModel
        editorWindow = window
        editorKeyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self else { return event }
            return self.handleEditorKey(event) ? nil : event
        }
        present(window)
    }

    /// config.json can't be read. Says so and offers to show the file, or to put it aside and start
    /// with a new one. True when a new one is in place.
    private func offerToStartOver(after error: Error) -> Bool {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = L("설정 파일을 읽을 수 없습니다.", "The settings file can't be read.")
        alert.informativeText = error.localizedDescription + "\n\n"
            + L("config.json을 직접 고치거나, 지금 파일을 따로 보관하고 새로 시작할 수 있습니다.",
                "You can fix config.json yourself, or keep this file aside and start with a new one.")
        alert.addButton(withTitle: L("Finder에서 보기", "Show in Finder"))
        alert.addButton(withTitle: L("보관하고 새로 시작", "Keep Aside and Start Over"))
        alert.addButton(withTitle: L("취소", "Cancel")).keyEquivalent = "\u{1b}" // Esc, whatever the language

        switch alert.runModal() {
        case .alertFirstButtonReturn:
            NSWorkspace.shared.activateFileViewerSelecting([ConfigStore.configURL])
            return false
        case .alertSecondButtonReturn:
            do {
                try ConfigStore.setAsideBrokenConfig()
                return true
            } catch {
                Dialogs.error(error.localizedDescription)
                return false
            }
        default:
            return false
        }
    }

    /// Asks what to do with unsaved changes in the group settings. False when the user wants to keep editing
    /// (or saving failed), so whatever was about to close the window should not.
    private func confirmClosingEditor() -> Bool {
        guard let window = editorWindow, let model = editorModel, model.hasUnsavedChanges else { return true }
        present(window)
        let alert = NSAlert()
        alert.messageText = L("그룹 설정의 변경 내용을 저장할까요?", "Save the changes to the group settings?")
        alert.informativeText = L("저장하지 않으면 변경 내용이 사라집니다.", "Your changes will be lost if you don't save them.")
        alert.addButton(withTitle: L("저장", "Save"))
        alert.addButton(withTitle: L("취소", "Cancel")).keyEquivalent = "\u{1b}" // Esc, whatever the language
        alert.addButton(withTitle: L("저장 안 함", "Don't Save"))
        switch alert.runModal() {
        case .alertFirstButtonReturn: return model.save()
        case .alertThirdButtonReturn: return true
        default: return false
        }
    }

    /// The close button, Cmd+W and Esc ask about unsaved changes; the Cancel button discards them as it says.
    func windowShouldClose(_ sender: NSWindow) -> Bool {
        sender === editorWindow ? confirmClosingEditor() : true
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        confirmClosingEditor() ? .terminateNow : .terminateCancel
    }

    /// Esc closes the window. F2 rename, Delete remove, Option+Up/Down reorder — only while the list
    /// (not a text field) has focus.
    private func handleEditorKey(_ event: NSEvent) -> Bool {
        guard let window = editorWindow, event.window === window, let model = editorModel else { return false }
        let mods = event.modifierFlags.intersection([.command, .control, .option, .shift])
        if event.keyCode == 53, mods.isEmpty {
            window.performClose(nil)
            return true
        }
        guard !(window.firstResponder is NSText), model.selectedIndex != nil else { return false }

        switch (event.keyCode, mods) {
        case (120, []): model.renameSelected(); return true      // F2
        case (51, []), (117, []): model.removeSelected(); return true // Delete, Forward Delete
        case (126, .option): model.moveSelected(-1); return true
        case (125, .option): model.moveSelected(1); return true
        default: return false
        }
    }

    // MARK: - Preferences window

    private func openPreferences() {
        popover.performClose(nil)
        if let preferencesWindow {
            present(preferencesWindow)
            return
        }

        let openAtLogin = LoginItem.isEnabled || LoginItem.needsApproval
        let before = prefs
        let view = PreferencesView(
            prefs: prefs,
            openAtLogin: openAtLogin,
            failedHotkey: prefs.hotkeyEnabled && hotkeyFailed ? prefs.hotkeyModifiers + "+" + prefs.hotkeyKey : nil,
            onSave: { [weak self] newPrefs, newOpenAtLogin in
                guard let self else { return }
                do {
                    try ConfigStore.save(newPrefs)
                    self.prefs = newPrefs
                } catch {
                    // The window is still up, in the language picked in it
                    Dialogs.error(error.localizedDescription, language: newPrefs.language)
                }
                self.preferencesWindow?.close() // applies the preferences (windowWillClose)

                if newOpenAtLogin != openAtLogin {
                    self.applyOpenAtLogin(newOpenAtLogin)
                }
                // Only when this save set the hotkey: an old failure is already shown in the popup and
                // the tooltip, and repeating it on every save (say, of the theme) would just nag.
                let hotkeyChanged = newPrefs.hotkeyEnabled != before.hotkeyEnabled
                    || newPrefs.hotkeyModifiers != before.hotkeyModifiers
                    || newPrefs.hotkeyKey != before.hotkeyKey
                if hotkeyChanged && self.prefs.hotkeyEnabled && self.hotkeyFailed {
                    let text = Hotkey.format(modifiers: self.prefs.hotkeyModifiers, key: self.prefs.hotkeyKey)
                    Dialogs.warning(
                        String(format: L("%@ 단축키를 등록하지 못했습니다.", "The hotkey %@ could not be registered."), text),
                        L("이 조합은 단축키로 쓸 수 없습니다. 환경 설정에서 다른 조합을 선택하세요.",
                          "This combination can't be used as a hotkey. Choose another one in the preferences."))
                }
            },
            onCancel: { [weak self] in self?.preferencesWindow?.close() },
            onOpenUpdate: { release in NSWorkspace.shared.open(release.url) },
            // Only this window follows the language picked in it; the rest of the app changes on Save.
            onLanguageChange: { [weak self] language in
                self?.preferencesWindow?.title = L("환경 설정", "Preferences", language: language)
            })

        let host = NSHostingController(rootView: view)
        host.sizingOptions = .preferredContentSize
        let window = NSWindow(contentViewController: host)
        window.title = L("환경 설정", "Preferences")
        window.styleMask = [.titled, .closable]
        window.isReleasedWhenClosed = false
        window.delegate = self
        window.center()

        preferencesWindow = window
        present(window)
    }

    private func applyOpenAtLogin(_ enabled: Bool) {
        do {
            try LoginItem.set(enabled)
        } catch {
            Dialogs.error(L("로그인 시 열기를 설정하지 못했습니다.", "Could not change Open at Login.")
                          + "\n" + error.localizedDescription)
            return
        }
        LoginItem.remember(enabled)
        if enabled && LoginItem.needsApproval {
            let alert = NSAlert()
            alert.messageText = L("로그인 항목에서 Groupa를 허용해 주세요.", "Allow Groupa in Login Items.")
            alert.informativeText = L("시스템 설정 > 일반 > 로그인 항목에서 Groupa를 켜야 로그인할 때 열립니다.",
                                      "Turn Groupa on in System Settings > General > Login Items so it opens at login.")
            alert.addButton(withTitle: L("시스템 설정 열기", "Open System Settings"))
            alert.addButton(withTitle: L("닫기", "Close"))
            if alert.runModal() == .alertFirstButtonReturn {
                LoginItem.openSystemSettings()
            }
        }
    }

    private func present(_ window: NSWindow) {
        NSApp.activate(ignoringOtherApps: true)
        window.makeKeyAndOrderFront(nil)
        window.orderFrontRegardless()
    }

    func windowWillClose(_ notification: Notification) {
        guard let window = notification.object as? NSWindow else { return }
        if window === editorWindow {
            if let editorKeyMonitor {
                NSEvent.removeMonitor(editorKeyMonitor)
            }
            editorKeyMonitor = nil
            editorWindow = nil
            editorModel = nil
        } else if window === preferencesWindow {
            preferencesWindow = nil
            // Also restores the hotkey that recording may have unregistered.
            applyPreferences()
        }
    }

    // MARK: - Main menu

    /// Not visible (menu bar app), but provides the standard shortcuts for text fields and windows.
    private func makeMainMenu() -> NSMenu {
        let main = NSMenu()

        let appItem = NSMenuItem()
        let appMenu = NSMenu()
        appMenu.addItem(withTitle: "Quit Groupa", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        appItem.submenu = appMenu
        main.addItem(appItem)

        let editItem = NSMenuItem()
        let editMenu = NSMenu(title: "Edit")
        editMenu.addItem(withTitle: "Undo", action: Selector(("undo:")), keyEquivalent: "z")
        editMenu.addItem(withTitle: "Redo", action: Selector(("redo:")), keyEquivalent: "Z")
        editMenu.addItem(.separator())
        editMenu.addItem(withTitle: "Cut", action: #selector(NSText.cut(_:)), keyEquivalent: "x")
        editMenu.addItem(withTitle: "Copy", action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        editMenu.addItem(withTitle: "Paste", action: #selector(NSText.paste(_:)), keyEquivalent: "v")
        editMenu.addItem(withTitle: "Select All", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
        editItem.submenu = editMenu
        main.addItem(editItem)

        let windowItem = NSMenuItem()
        let windowMenu = NSMenu(title: "Window")
        windowMenu.addItem(withTitle: "Close", action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w")
        windowItem.submenu = windowMenu
        main.addItem(windowItem)

        return main
    }
}
