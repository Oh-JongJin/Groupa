import AppKit

/// What a copy of Groupa does at launch about the other copies: the one that is running and the one in
/// the Applications folder.
///
/// A download is unzipped and opened wherever it landed, usually while the old version is still running
/// from Applications. Before this, the new copy saw the old one and exited without a word. Now the newer
/// one wins: it offers to replace the old copy, quits it, and starts again from where that one was.
enum Installer {
    /// A copy of the app on disk.
    struct Copy: Equatable {
        let url: URL
        let version: String
    }

    enum Plan: Equatable {
        /// Start normally.
        case run
        /// A copy that is not older is already running: leave it alone.
        case quit
        /// An older copy is running and this one stays where it is: quit that one and start.
        case takeOver
        /// Replace `target`, an older copy (running when `running` is true), with this one and start it there.
        case update(target: Copy, running: Bool)
        /// Not in an Applications folder, and none of them has Groupa: offer to put it at `target`.
        case install(target: URL)
    }

    static let replacingArgument = "--replacing"
    private static let dontAskToInstallKey = "install.dontAsk"

    // MARK: - Deciding

    /// - Parameters:
    ///   - own: this copy.
    ///   - running: the other copies that are running.
    ///   - installed: the copies found in `applicationFolders`.
    ///   - applicationFolders: /Applications and ~/Applications, in the order to prefer them.
    ///   - appName: "Groupa.app". A download can be called "Groupa 2.app"; the installed one never is.
    ///   - canReplace: whether the item at a URL can be swapped for another (or created there).
    ///   - exists: whether anything is at a URL. Something else called Groupa.app is never overwritten.
    ///   - mayAsk: false for a launch with arguments (scripts, debugging), which never asks or replaces.
    ///   - askToInstall: false once the user ticked "Don't ask again".
    static func plan(own: Copy, running: [Copy], installed: [Copy], applicationFolders: [URL], appName: String,
                     canReplace: (URL) -> Bool, exists: (URL) -> Bool, mayAsk: Bool, askToInstall: Bool) -> Plan {
        let ownIsInstalled = applicationFolders.contains { isInside(own.url, folder: $0) }

        if !running.isEmpty {
            let allOlder = running.allSatisfy { UpdateChecker.isNewer(own.version, than: $0.version) }
            guard mayAsk, allOlder else { return .quit }
            // Replace the running copy where it is, so "Open at Login" and the user's habits keep pointing
            // at the right app. Not when this copy already is in Applications, or that one can't be written.
            if !ownIsInstalled, running.count == 1, let other = running.first,
               !samePlace(other.url, own.url), canReplace(other.url) {
                return .update(target: other, running: true)
            }
            return .takeOver
        }

        guard mayAsk, !ownIsInstalled else { return .run }
        if let old = installed.first(where: { UpdateChecker.isNewer(own.version, than: $0.version) && canReplace($0.url) }) {
            return .update(target: old, running: false)
        }
        let places = applicationFolders.map { $0.appendingPathComponent(appName) }
        if installed.isEmpty, askToInstall, let free = places.first(where: { !exists($0) && canReplace($0) }) {
            return .install(target: free)
        }
        return .run
    }

    static func samePlace(_ a: URL, _ b: URL) -> Bool {
        a.standardizedFileURL.path == b.standardizedFileURL.path
    }

    static func isInside(_ url: URL, folder: URL) -> Bool {
        let folderPath = folder.standardizedFileURL.path
        return url.standardizedFileURL.path.hasPrefix(folderPath.hasSuffix("/") ? folderPath : folderPath + "/")
    }

    /// The process this one was started to replace: `--replacing 1234`.
    static func replacedPID(in arguments: [String]) -> pid_t? {
        guard let index = arguments.firstIndex(of: replacingArgument), index + 1 < arguments.count,
              let pid = pid_t(arguments[index + 1]), pid > 0 else { return nil }
        return pid
    }

    // MARK: - Looking around

    /// The copy of this app in the bundle at `url` (read from the file, not from a cache); nil when there
    /// is none, or it is another app.
    static func copy(at url: URL, bundleID: String) -> Copy? {
        let plist = url.appendingPathComponent("Contents/Info.plist")
        guard let info = NSDictionary(contentsOf: plist),
              info["CFBundleIdentifier"] as? String == bundleID,
              let version = info["CFBundleShortVersionString"] as? String else { return nil }
        return Copy(url: url, version: version)
    }

    /// Gatekeeper runs a downloaded app from a random read-only folder until the user moves it.
    static func isTranslocated(_ url: URL) -> Bool {
        url.path.contains("/AppTranslocation/")
    }

    static func canReplace(_ url: URL) -> Bool {
        !isTranslocated(url) && FileManager.default.isWritableFile(atPath: url.deletingLastPathComponent().path)
    }

    static var applicationFolders: [URL] {
        let fm = FileManager.default
        return fm.urls(for: .applicationDirectory, in: .localDomainMask)
            + fm.urls(for: .applicationDirectory, in: .userDomainMask)
    }

    private static func isAlive(_ pid: pid_t) -> Bool {
        kill(pid, 0) == 0 || errno == EPERM
    }

    private static func waitForExit(of pids: [pid_t], timeout: TimeInterval) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while pids.contains(where: isAlive) {
            if Date() >= deadline { return false }
            Thread.sleep(forTimeInterval: 0.1)
        }
        return true
    }

    private static func otherInstances(bundleID: String, except replaced: pid_t?) -> [NSRunningApplication] {
        NSRunningApplication.runningApplications(withBundleIdentifier: bundleID).filter {
            $0.processIdentifier != getpid() && $0.processIdentifier != replaced && !$0.isTerminated
        }
    }

    /// What this launch should do. No windows; `.quit` is acted on by the caller.
    static func launchPlan(arguments: [String] = CommandLine.arguments) -> Plan {
        // Only the .app bundle is a single instance; `swift run` has no bundle identifier.
        guard let bundleID = Bundle.main.bundleIdentifier else { return .run }

        // Started by the copy it replaces, which exits right after: wait for that rather than see it and quit.
        let replaced = replacedPID(in: arguments)
        if let replaced { _ = waitForExit(of: [replaced], timeout: 5) }

        let own = Copy(url: Bundle.main.bundleURL, version: UpdateChecker.currentVersion)
        let running = otherInstances(bundleID: bundleID, except: replaced).map { app -> Copy in
            // A copy that can't be read counts as not older, so it is left alone.
            let url = app.bundleURL ?? own.url
            return copy(at: url, bundleID: bundleID) ?? Copy(url: url, version: own.version)
        }
        let folders = applicationFolders
        let appName = ((Bundle.main.object(forInfoDictionaryKey: "CFBundleName") as? String) ?? "Groupa") + ".app"
        let installed = folders.compactMap { copy(at: $0.appendingPathComponent(appName), bundleID: bundleID) }
        return plan(own: own, running: running, installed: installed, applicationFolders: folders, appName: appName,
                    canReplace: canReplace, exists: { FileManager.default.fileExists(atPath: $0.path) },
                    mayAsk: arguments.count <= 1,
                    askToInstall: !UserDefaults.standard.bool(forKey: dontAskToInstallKey))
    }

    // MARK: - Files

    /// Puts a copy of the bundle at `source` at `target`, replacing what is there. The old item goes back
    /// if the new one can't be put in place.
    static func replace(_ target: URL, with source: URL) throws {
        let fm = FileManager.default
        // A folder on the same volume as the target, so the swap is two renames.
        let staging = try fm.url(for: .itemReplacementDirectory, in: .userDomainMask, appropriateFor: target, create: true)
        defer { try? fm.removeItem(at: staging) }

        let new = staging.appendingPathComponent("new", isDirectory: true).appendingPathComponent(target.lastPathComponent)
        try fm.createDirectory(at: new.deletingLastPathComponent(), withIntermediateDirectories: true)
        try fm.copyItem(at: source, to: new)
        // The user already let this very app run. Without this the copy would be held back again as a
        // new download, this time with nobody having opened it from Finder.
        removeQuarantine(new)

        let old = staging.appendingPathComponent("old", isDirectory: true).appendingPathComponent(target.lastPathComponent)
        let hadOld = fm.fileExists(atPath: target.path)
        if hadOld {
            try fm.createDirectory(at: old.deletingLastPathComponent(), withIntermediateDirectories: true)
            try fm.moveItem(at: target, to: old)
        }
        do {
            try fm.moveItem(at: new, to: target)
        } catch {
            if hadOld { try? fm.moveItem(at: old, to: target) }
            throw error
        }
    }

    private static func removeQuarantine(_ url: URL) {
        let name = "com.apple.quarantine"
        removexattr(url.path, name, XATTR_NOFOLLOW)
        guard let items = FileManager.default.enumerator(at: url, includingPropertiesForKeys: nil) else { return }
        for case let item as URL in items {
            removexattr(item.path, name, XATTR_NOFOLLOW)
        }
    }

    /// Starts the app at `url` as a new process that waits for this one to exit. True when it was started.
    static func relaunch(_ url: URL) -> Bool {
        let open = Process()
        open.executableURL = URL(fileURLWithPath: "/usr/bin/open")
        open.arguments = ["-n", url.path, "--args", replacingArgument, String(getpid())]
        do {
            try open.run()
        } catch {
            return false
        }
        open.waitUntilExit()
        return open.terminationStatus == 0
    }

    // MARK: - Carrying out

    /// Carries out the plan, asking the user where it says so. Returns when this process should go on
    /// starting; exits when another copy runs instead.
    static func carryOut(_ plan: Plan) {
        switch plan {
        case .run:
            return
        case .quit:
            exit(0)
        case .takeOver:
            if !quitOthers() { exit(0) }
        case .update(let target, let running):
            guard askToUpdate(target, running: running) else {
                if running { exit(0) }
                return
            }
            if running && !quitOthers() { exit(0) }
            install(at: target.url)
        case .install(let target):
            guard askToInstall(target) else { return }
            install(at: target)
        }
    }

    /// Copies this app to `target` and starts it there. On failure says so and lets this copy go on.
    private static func install(at target: URL) {
        do {
            try replace(target, with: Bundle.main.bundleURL)
        } catch {
            NSApp.activate(ignoringOtherApps: true)
            Dialogs.warning(
                L("Groupa를 바꾸지 못했습니다.", "Groupa could not be replaced."),
                error.localizedDescription + "\n\n"
                    + String(format: L("Finder에서 Groupa.app을 ‘%@’ 폴더로 직접 옮겨 주세요.",
                                       "Move Groupa.app to the “%@” folder yourself in Finder."), folderName(target)))
            return
        }
        if relaunch(target) { exit(0) }
    }

    /// Quits the other running copies. False when one of them stays and the user gives up.
    private static func quitOthers() -> Bool {
        guard let bundleID = Bundle.main.bundleIdentifier else { return true }
        var timeout: TimeInterval = 10
        while true {
            let others = otherInstances(bundleID: bundleID, except: nil)
            others.forEach { $0.terminate() }
            if waitForExit(of: others.map(\.processIdentifier), timeout: timeout) { return true }

            // Most likely it is asking about unsaved group settings, which only the user can answer.
            NSApp.activate(ignoringOtherApps: true)
            let alert = NSAlert()
            alert.alertStyle = .warning
            alert.messageText = L("실행 중인 Groupa가 아직 종료되지 않았습니다.", "The running Groupa has not quit yet.")
            alert.informativeText = L(
                "그쪽에서 그룹 설정을 저장할지 묻고 있으면 먼저 답해 주세요. 그래도 안 되면 메뉴 막대의 Groupa 아이콘을 오른쪽 클릭해 종료한 뒤 다시 시도하세요.",
                "If it is asking whether to save the group settings, answer that first. Otherwise right-click the Groupa icon in the menu bar, quit it, and try again.")
            alert.addButton(withTitle: L("다시 시도", "Try Again"))
            alert.addButton(withTitle: L("취소", "Cancel")).keyEquivalent = "\u{1b}"
            if alert.runModal() != .alertFirstButtonReturn { return false }
            timeout = 3
        }
    }

    private static func folderName(_ target: URL) -> String {
        FileManager.default.displayName(atPath: target.deletingLastPathComponent().path)
    }

    private static func askToUpdate(_ target: Copy, running: Bool) -> Bool {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.messageText = String(format: L("Groupa를 v%@ 버전으로 업데이트할까요?", "Update Groupa to v%@?"),
                                   UpdateChecker.currentVersion)
        let folder = folderName(target.url)
        let what = running
            ? String(format: L("지금 실행 중인 버전은 v%@입니다. ‘%@’ 폴더의 Groupa를 이 버전으로 바꾸고 거기서 다시 엽니다.",
                               "The version running now is v%@. Groupa in the “%@” folder is replaced with this version and opened from there."),
                     target.version, folder)
            : String(format: L("‘%@’ 폴더에 있는 버전은 v%@입니다. 그 Groupa를 이 버전으로 바꾸고 거기서 엽니다.",
                               "The version in the “%@” folder is v%@. It is replaced with this version and opened from there."),
                     folder, target.version)
        alert.informativeText = what + " "
            + L("설정은 그대로 유지되고, 내려받은 Groupa.app은 그 뒤에 지워도 됩니다.",
                "Your settings are kept, and the downloaded Groupa.app can be deleted afterwards.")
        alert.addButton(withTitle: L("업데이트", "Update"))
        alert.addButton(withTitle: running ? L("취소", "Cancel") : L("나중에", "Not Now")).keyEquivalent = "\u{1b}"
        return alert.runModal() == .alertFirstButtonReturn
    }

    private static func askToInstall(_ target: URL) -> Bool {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        let folder = folderName(target)
        alert.messageText = String(format: L("Groupa를 ‘%@’ 폴더에 설치할까요?", "Install Groupa in the “%@” folder?"), folder)
        alert.informativeText = L("Groupa를 그 폴더에 복사하고 거기서 엽니다. 내려받은 Groupa.app은 그 뒤에 지워도 됩니다.",
                                  "Groupa is copied to that folder and opened from there. The downloaded Groupa.app can be deleted afterwards.")
        alert.addButton(withTitle: L("설치", "Install"))
        alert.addButton(withTitle: L("나중에", "Not Now")).keyEquivalent = "\u{1b}"
        alert.showsSuppressionButton = true
        alert.suppressionButton?.title = L("다시 묻지 않음", "Don't ask again")

        let install = alert.runModal() == .alertFirstButtonReturn
        if !install, alert.suppressionButton?.state == .on {
            UserDefaults.standard.set(true, forKey: dontAskToInstallKey)
        }
        return install
    }
}
