import XCTest
@testable import Groupa

final class ConfigTests: TempConfigTestCase {
    private func decode(_ json: String) throws -> AppConfig {
        try JSONDecoder().decode(AppConfig.self, from: Data(json.utf8))
    }

    func testGroupsFormat() throws {
        let config = try decode(#"{"groups":[{"group_name":"Work","apps":[{"name":"Web","path":"https://example.com"},{"path":"Safari"}]}]}"#)
        XCTAssertEqual(config.groups.count, 1)
        XCTAssertEqual(config.groups[0].groupName, "Work")
        XCTAssertEqual(config.groups[0].apps, [AppEntry(name: "Web", path: "https://example.com"), AppEntry(path: "Safari")])
    }

    func testLegacySingleGroupFormat() throws {
        let config = try decode(#"{"group_name":"Old","apps":[{"path":"Safari"}]}"#)
        XCTAssertEqual(config.groups.map(\.groupName), ["Old"])
        XCTAssertEqual(config.groups[0].apps.map(\.path), ["Safari"])
    }

    func testEmptyFileContentsStillGiveOneGroup() throws {
        XCTAssertEqual(try decode("{}").groups.count, 1)
        XCTAssertEqual(try decode(#"{"groups":[]}"#).groups.count, 1)
    }

    func testMissingAndNullFieldsGetDefaults() throws {
        let config = try decode(#"{"groups":[{"group_name":null,"apps":[{"name":null,"path":"x"},{}]}]}"#)
        XCTAssertEqual(config.groups[0].groupName, "Groupa")
        XCTAssertEqual(config.groups[0].apps, [AppEntry(path: "x"), AppEntry(path: "")])
    }

    func testEncodingWritesOnlyTheGroupsFormat() throws {
        let data = try JSONEncoder().encode(try decode(#"{"group_name":"Old","apps":[{"path":"Safari"}]}"#))
        let object = try XCTUnwrap(JSONSerialization.jsonObject(with: data) as? [String: Any])
        XCTAssertEqual(Array(object.keys), ["groups"])
    }

    func testFirstLoadWritesTheDefaultConfig() throws {
        XCTAssertFalse(FileManager.default.fileExists(atPath: ConfigStore.configURL.path))
        let config = try ConfigStore.load()
        XCTAssertEqual(config.groups, AppConfig.defaultConfig.groups)
        XCTAssertTrue(FileManager.default.fileExists(atPath: ConfigStore.configURL.path))
    }

    func testSaveAndLoadRoundTrip() throws {
        try writeConfig([("A", ["Safari", "~/Downloads"]), ("한글 그룹", ["https://example.com/a b"])])
        let loaded = try ConfigStore.load()
        XCTAssertEqual(loaded.groups.map(\.groupName), ["A", "한글 그룹"])
        XCTAssertEqual(try savedPaths(), [["Safari", "~/Downloads"], ["https://example.com/a b"]])
        // Slashes stay readable for people who edit the file by hand
        let text = try String(contentsOf: ConfigStore.configURL, encoding: .utf8)
        XCTAssertTrue(text.contains("https://example.com/a b"))
    }

    func testUnreadableConfigThrowsAndIsLeftAlone() throws {
        let broken = #"{ "groups": [ oops"#
        try writeRawConfig(broken)
        XCTAssertThrowsError(try ConfigStore.load())
        XCTAssertEqual(try String(contentsOf: ConfigStore.configURL, encoding: .utf8), broken)
    }

    func testSetAsideBrokenConfigKeepsItsContents() throws {
        let broken = #"{ "groups": [ oops"#
        try writeRawConfig(broken)
        let backup = try ConfigStore.setAsideBrokenConfig()

        XCTAssertTrue(backup.lastPathComponent.hasPrefix("config.broken-"))
        XCTAssertEqual(try String(contentsOf: backup, encoding: .utf8), broken)
        XCTAssertFalse(FileManager.default.fileExists(atPath: ConfigStore.configURL.path))
        // The next load starts over with the default
        XCTAssertEqual(try ConfigStore.load().groups, AppConfig.defaultConfig.groups)
    }
}

final class PreferencesTests: TempConfigTestCase {
    func testDefaultsWhenThereIsNoFile() {
        let prefs = ConfigStore.loadPreferences()
        XCTAssertEqual(prefs, Preferences())
        XCTAssertEqual(prefs.theme, "system")
        XCTAssertEqual(prefs.language, "system")
        XCTAssertFalse(prefs.hotkeyEnabled)
        XCTAssertEqual(prefs.hotkeyModifiers + "+" + prefs.hotkeyKey, "Ctrl+Shift+G")
        XCTAssertEqual(prefs.popupPosition, "taskbar")
        XCTAssertTrue(prefs.updateCheckEnabled)
    }

    func testDefaultsWhenTheFileIsUnreadable() throws {
        try "{ nope".write(to: ConfigStore.preferencesURL, atomically: true, encoding: .utf8)
        XCTAssertEqual(ConfigStore.loadPreferences(), Preferences())
    }

    func testPartialFileKeepsDefaultsForTheRest() throws {
        try #"{"theme":"dark","hotkey_enabled":true}"#.write(to: ConfigStore.preferencesURL, atomically: true, encoding: .utf8)
        let prefs = ConfigStore.loadPreferences()
        XCTAssertEqual(prefs.theme, "dark")
        XCTAssertTrue(prefs.hotkeyEnabled)
        XCTAssertEqual(prefs.hotkeyKey, "G")
    }

    func testRoundTripUsesTheWindowsKeyNames() throws {
        var prefs = Preferences()
        prefs.theme = "light"
        prefs.language = "ko"
        prefs.hotkeyEnabled = true
        prefs.hotkeyModifiers = "Ctrl+Alt"
        prefs.hotkeyKey = "Space"
        prefs.popupPosition = "cursor"
        prefs.updateCheckEnabled = false
        try ConfigStore.save(prefs)

        XCTAssertEqual(ConfigStore.loadPreferences(), prefs)
        let object = try XCTUnwrap(JSONSerialization.jsonObject(with: Data(contentsOf: ConfigStore.preferencesURL)) as? [String: Any])
        XCTAssertEqual(Set(object.keys), ["theme", "language", "hotkey_enabled", "hotkey_modifiers", "hotkey_key",
                                          "popup_position", "update_check_enabled"])
    }
}
