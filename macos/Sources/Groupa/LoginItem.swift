import ServiceManagement

/// "Open at Login", kept by macOS itself (System Settings > General > Login Items), not in preferences.json.
enum LoginItem {
    static var isEnabled: Bool {
        SMAppService.mainApp.status == .enabled
    }

    /// Registered, but the user still has to allow it in System Settings.
    static var needsApproval: Bool {
        SMAppService.mainApp.status == .requiresApproval
    }

    /// Throws when macOS refuses (for example when the app runs from a translocated or read-only location).
    static func set(_ enabled: Bool) throws {
        let service = SMAppService.mainApp
        if enabled {
            if service.status != .enabled {
                try service.register()
            }
        } else if service.status == .enabled || service.status == .requiresApproval {
            try service.unregister()
        }
    }

    // MARK: - Keeping it across updates

    // Groupa is not signed with a developer certificate, so macOS takes every new version for another
    // app and the registration made by the old one does not carry over: after an update the app no
    // longer opened at login. What the user chose is therefore also kept here, with the build that
    // registered it, and put back by the first launch of a new build.

    private static let wantedKey = "loginItem.wanted"
    private static let buildKey = "loginItem.build"

    enum Repair: Equatable {
        case nothing
        /// macOS has it: note the choice and this build.
        case remember
        /// Chosen, but gone since another build registered it: register again.
        case register
        /// Chosen, but gone although this very build registered it: the user removed it in System Settings.
        case forget
    }

    static func repair(wanted: Bool, registered: Bool, registeredBy build: String?, currentBuild: String) -> Repair {
        if registered { return .remember }
        guard wanted else { return .nothing }
        return build == currentBuild ? .forget : .register
    }

    /// Changes with every build, also between two builds of one version.
    static var currentBuild: String {
        let version = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? ""
        let attributes = Bundle.main.executableURL.flatMap { try? FileManager.default.attributesOfItem(atPath: $0.path) }
        let modified = (attributes?[.modificationDate] as? Date)?.timeIntervalSince1970 ?? 0
        let size = (attributes?[.size] as? NSNumber)?.int64Value ?? 0
        return "\(version)-\(Int64(modified))-\(size)"
    }

    /// The user's choice in the preferences, after `set`.
    static func remember(_ enabled: Bool, defaults: UserDefaults = .standard) {
        defaults.set(enabled, forKey: wantedKey)
        if enabled {
            defaults.set(currentBuild, forKey: buildKey)
        } else {
            defaults.removeObject(forKey: buildKey)
        }
    }

    /// At launch: puts "Open at Login" back when an update lost it. Never asks or reports: a failure is
    /// tried again by the next launch, and the preferences show the real state.
    static func restoreAfterUpdate(defaults: UserDefaults = .standard) {
        let status = SMAppService.mainApp.status
        switch repair(wanted: defaults.bool(forKey: wantedKey),
                      registered: status == .enabled || status == .requiresApproval,
                      registeredBy: defaults.string(forKey: buildKey),
                      currentBuild: currentBuild) {
        case .nothing:
            break
        case .remember:
            remember(true, defaults: defaults)
        case .register:
            if (try? SMAppService.mainApp.register()) != nil {
                remember(true, defaults: defaults)
            }
        case .forget:
            remember(false, defaults: defaults)
        }
    }

    static func openSystemSettings() {
        SMAppService.openSystemSettingsLoginItems()
    }
}
