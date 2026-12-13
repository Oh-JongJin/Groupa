import AppKit

/// A config entry resolved to something that can be shown and opened.
struct LaunchItem: Identifiable {
    let id = UUID()
    private(set) var entry: AppEntry
    let url: URL?
    let icon: NSImage
    /// Name used when the entry has no custom name.
    private(set) var autoName: String

    var isAvailable: Bool { url != nil }

    var name: String {
        let custom = entry.name.trimmingCharacters(in: .whitespaces)
        return custom.isEmpty ? autoName : custom
    }

    /// Path line for the group editor; empty when it would repeat the name (URLs).
    var secondaryText: String {
        // Only file paths: abbreviating a URL as a path would collapse the "//" after the scheme.
        let shown = isWebURL ? entry.path : (entry.path as NSString).abbreviatingWithTildeInPath
        return shown == name ? "" : shown
    }

    init(entry: AppEntry) {
        self.entry = entry
        url = Self.resolve(entry.path)

        if let url, url.isFileURL {
            let display = FileManager.default.displayName(atPath: url.path)
            autoName = display.hasSuffix(".app") ? String(display.dropLast(4)) : display
        } else if let url {
            autoName = url.host ?? url.absoluteString
        } else {
            autoName = entry.path
        }

        icon = Self.icon(for: url)
    }

    /// Host plus path ("github.com/anthropics") for a web URL, nil for anything else.
    private var detailedURLName: String? {
        guard let url, !url.isFileURL, let host = url.host else { return nil }
        var path = url.path.removingPercentEncoding ?? url.path
        while path.hasSuffix("/") { path.removeLast() }
        return path.isEmpty ? nil : host + path
    }

    /// Web URLs are named after their host; several from one site would all read the same, so those
    /// get the path as well.
    mutating func useDetailedURLName() {
        if let detailed = detailedURLName { autoName = detailed }
    }

    var isWebURL: Bool { url.map { !$0.isFileURL } ?? false }

    /// Sets a custom name. Empty, or the same as the automatic name, keeps the automatic one.
    mutating func rename(_ newName: String) {
        let trimmed = newName.trimmingCharacters(in: .whitespaces)
        entry.name = trimmed == autoName ? "" : trimmed
    }

    /// Accepts a web URL, an absolute or ~ path, or a bare app name ("Safari").
    static func resolve(_ raw: String) -> URL? {
        let path = raw.trimmingCharacters(in: .whitespaces)
        if path.isEmpty { return nil }

        if path.contains("://"), let url = URL(string: path), url.scheme != nil {
            return url
        }

        let fm = FileManager.default
        let expanded = (path as NSString).expandingTildeInPath
        if expanded.hasPrefix("/") {
            return fm.fileExists(atPath: expanded) ? URL(fileURLWithPath: expanded) : nil
        }

        let appName = path.hasSuffix(".app") ? path : path + ".app"
        let searchDirs = [
            "/Applications",
            "/System/Applications",
            "/System/Applications/Utilities",
            "/Applications/Utilities",
            ("~/Applications" as NSString).expandingTildeInPath,
        ]
        for dir in searchDirs {
            let candidate = (dir as NSString).appendingPathComponent(appName)
            if fm.fileExists(atPath: candidate) {
                return URL(fileURLWithPath: candidate)
            }
        }
        return nil
    }

    private static func icon(for url: URL?) -> NSImage {
        guard let url else {
            return NSImage(systemSymbolName: "questionmark.square.dashed", accessibilityDescription: nil) ?? NSImage()
        }
        if url.isFileURL {
            // Resolve symlinks (e.g. /Applications/Safari.app) so the icon has no alias badge.
            return NSWorkspace.shared.icon(forFile: url.resolvingSymlinksInPath().path)
        }
        // Web URL: show the app that will open it (the default browser).
        if let handler = NSWorkspace.shared.urlForApplication(toOpen: url) {
            return NSWorkspace.shared.icon(forFile: handler.path)
        }
        return NSImage(systemSymbolName: "globe", accessibilityDescription: nil) ?? NSImage()
    }
}

struct LaunchGroup {
    var name: String
    var items: [LaunchItem]

    init(name: String, items: [LaunchItem] = []) {
        self.name = name
        self.items = items
    }

    init(_ group: AppGroup) {
        name = group.groupName
        items = group.apps.map(LaunchItem.init(entry:))
        disambiguateURLNames()
    }

    /// Gives web URLs that would show the same name as another item their path too.
    mutating func disambiguateURLNames() {
        var counts: [String: Int] = [:]
        for item in items { counts[item.name, default: 0] += 1 }
        for index in items.indices where items[index].isWebURL && counts[items[index].name, default: 0] > 1 {
            items[index].useDetailedURLName()
        }
    }

    var appGroup: AppGroup {
        AppGroup(groupName: name, apps: items.map(\.entry))
    }
}
