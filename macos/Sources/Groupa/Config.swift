import Foundation

// Same schema as the Windows app's config.json:
// { "groups": [ { "group_name": "...", "apps": [ { "name": "", "path": "..." } ] } ] }

struct AppEntry: Codable, Equatable {
    var name: String
    var path: String

    init(name: String = "", path: String) {
        self.name = name
        self.path = path
    }

    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        name = try c.decodeIfPresent(String.self, forKey: .name) ?? ""
        path = try c.decodeIfPresent(String.self, forKey: .path) ?? ""
    }
}

struct AppGroup: Codable, Equatable {
    var groupName: String
    var apps: [AppEntry]

    enum CodingKeys: String, CodingKey {
        case groupName = "group_name"
        case apps
    }

    init(groupName: String, apps: [AppEntry]) {
        self.groupName = groupName
        self.apps = apps
    }

    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        groupName = try c.decodeIfPresent(String.self, forKey: .groupName) ?? "Groupa"
        apps = try c.decodeIfPresent([AppEntry].self, forKey: .apps) ?? []
    }
}

struct AppConfig: Codable {
    var groups: [AppGroup]

    enum CodingKeys: String, CodingKey {
        case groups
        // Legacy single-group format
        case groupName = "group_name"
        case apps
    }

    init(groups: [AppGroup]) {
        self.groups = groups
    }

    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        groups = try c.decodeIfPresent([AppGroup].self, forKey: .groups) ?? []
        if groups.isEmpty, let apps = try c.decodeIfPresent([AppEntry].self, forKey: .apps) {
            let name = try c.decodeIfPresent(String.self, forKey: .groupName) ?? "Groupa"
            groups = [AppGroup(groupName: name, apps: apps)]
        }
        if groups.isEmpty {
            groups = [AppGroup(groupName: "Groupa", apps: [])]
        }
    }

    func encode(to encoder: Encoder) throws {
        var c = encoder.container(keyedBy: CodingKeys.self)
        try c.encode(groups, forKey: .groups)
    }

    static let defaultConfig = AppConfig(groups: [
        AppGroup(groupName: "Groupa", apps: [
            AppEntry(path: "/Applications/Safari.app"),
            AppEntry(path: "/System/Applications/Calculator.app"),
            AppEntry(path: "/System/Applications/TextEdit.app"),
            AppEntry(path: "~/Downloads"),
        ])
    ])
}

/// Same keys as the Windows app's preferences.json.
struct Preferences: Codable, Equatable {
    var theme = "system"            // system | dark | light
    var language = "system"         // system | ko | en
    var hotkeyEnabled = false
    var hotkeyModifiers = "Ctrl+Shift"
    var hotkeyKey = "G"
    var popupPosition = "taskbar"   // taskbar (menu bar icon) | cursor
    var updateCheckEnabled = true   // look for a newer release about once a day

    enum CodingKeys: String, CodingKey {
        case theme, language
        case hotkeyEnabled = "hotkey_enabled"
        case hotkeyModifiers = "hotkey_modifiers"
        case hotkeyKey = "hotkey_key"
        case popupPosition = "popup_position"
        case updateCheckEnabled = "update_check_enabled"
    }

    init() {}

    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        let d = Preferences()
        theme = try c.decodeIfPresent(String.self, forKey: .theme) ?? d.theme
        language = try c.decodeIfPresent(String.self, forKey: .language) ?? d.language
        hotkeyEnabled = try c.decodeIfPresent(Bool.self, forKey: .hotkeyEnabled) ?? d.hotkeyEnabled
        hotkeyModifiers = try c.decodeIfPresent(String.self, forKey: .hotkeyModifiers) ?? d.hotkeyModifiers
        hotkeyKey = try c.decodeIfPresent(String.self, forKey: .hotkeyKey) ?? d.hotkeyKey
        popupPosition = try c.decodeIfPresent(String.self, forKey: .popupPosition) ?? d.popupPosition
        updateCheckEnabled = try c.decodeIfPresent(Bool.self, forKey: .updateCheckEnabled) ?? d.updateCheckEnabled
    }
}

enum ConfigStore {
    /// The tests point this at a temporary folder so they never touch the real settings.
    static var directoryOverride: URL?

    static var directory: URL {
        if let directoryOverride { return directoryOverride }
        return FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent("Groupa", isDirectory: true)
    }

    static var configURL: URL { directory.appendingPathComponent("config.json") }
    static var preferencesURL: URL { directory.appendingPathComponent("preferences.json") }

    /// Loads config.json, writing the default one on first run.
    static func load() throws -> AppConfig {
        if !FileManager.default.fileExists(atPath: configURL.path) {
            try save(AppConfig.defaultConfig)
            return AppConfig.defaultConfig
        }
        return try JSONDecoder().decode(AppConfig.self, from: Data(contentsOf: configURL))
    }

    static func save(_ config: AppConfig) throws {
        try write(config, to: configURL)
    }

    static func loadPreferences() -> Preferences {
        guard let data = try? Data(contentsOf: preferencesURL),
              let prefs = try? JSONDecoder().decode(Preferences.self, from: data) else {
            return Preferences()
        }
        return prefs
    }

    static func save(_ preferences: Preferences) throws {
        try write(preferences, to: preferencesURL)
    }

    /// Moves a config.json that can't be read out of the way, keeping its contents
    /// ("config.broken-20261214-153000.json"). Returns where it went.
    @discardableResult
    static func setAsideBrokenConfig() throws -> URL {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "yyyyMMdd-HHmmss"
        let backup = directory.appendingPathComponent("config.broken-\(formatter.string(from: Date())).json")
        try FileManager.default.moveItem(at: configURL, to: backup)
        return backup
    }

    private static func write<T: Encodable>(_ value: T, to url: URL) throws {
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .withoutEscapingSlashes]
        try encoder.encode(value).write(to: url, options: .atomic)
    }
}
