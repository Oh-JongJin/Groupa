import AppKit

// `Groupa --dump` prints how config.json resolves, without starting the UI.
if CommandLine.arguments.contains("--dump") {
    do {
        let config = try ConfigStore.load()
        print(ConfigStore.configURL.path)
        for group in config.groups {
            print("[\(group.groupName)]")
            for (index, entry) in group.apps.enumerated() {
                let item = LaunchItem(entry: entry)
                let target = item.url.map { $0.isFileURL ? $0.path : $0.absoluteString } ?? "NOT FOUND (\(entry.path))"
                print("  \(index + 1). \(item.name) -> \(target)")
            }
        }
        exit(0)
    } catch {
        FileHandle.standardError.write(Data("config error: \(error)\n".utf8))
        exit(1)
    }
}

// Single instance (only meaningful when running from the .app bundle).
if let bundleID = Bundle.main.bundleIdentifier,
   NSRunningApplication.runningApplications(withBundleIdentifier: bundleID).count > 1 {
    exit(0)
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory) // menu bar only, no Dock icon
app.run()
