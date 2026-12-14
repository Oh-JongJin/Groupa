import XCTest
@testable import Groupa

/// Gives each test its own empty settings folder, so nothing reads or writes the real one.
class TempConfigTestCase: XCTestCase {
    private(set) var folder: URL!

    override func setUpWithError() throws {
        folder = FileManager.default.temporaryDirectory
            .appendingPathComponent("GroupaTests-\(UUID().uuidString)", isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        ConfigStore.directoryOverride = folder
    }

    override func tearDownWithError() throws {
        ConfigStore.directoryOverride = nil
        try? FileManager.default.removeItem(at: folder)
    }

    func writeConfig(_ groups: [(name: String, paths: [String])]) throws {
        try ConfigStore.save(AppConfig(groups: groups.map { group in
            AppGroup(groupName: group.name, apps: group.paths.map { AppEntry(path: $0) })
        }))
    }

    func writeRawConfig(_ text: String) throws {
        try text.write(to: ConfigStore.configURL, atomically: true, encoding: .utf8)
    }

    /// The paths in config.json, group by group.
    func savedPaths() throws -> [[String]] {
        try ConfigStore.load().groups.map { $0.apps.map(\.path) }
    }
}
