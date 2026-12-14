import XCTest
@testable import Groupa

final class LaunchItemTests: XCTestCase {
    private func item(_ path: String, name: String = "") -> LaunchItem {
        LaunchItem(entry: AppEntry(name: name, path: path))
    }

    private func group(_ entries: [(name: String, path: String)]) -> LaunchGroup {
        LaunchGroup(AppGroup(groupName: "g", apps: entries.map { AppEntry(name: $0.name, path: $0.path) }))
    }

    // MARK: Resolving paths

    func testResolvesWebURLs() {
        XCTAssertEqual(LaunchItem.resolve("https://example.com/a")?.absoluteString, "https://example.com/a")
        XCTAssertEqual(LaunchItem.resolve("  https://example.com  ")?.host, "example.com")
        XCTAssertNotNil(LaunchItem.resolve("obsidian://open?vault=x"))
    }

    func testResolvesExistingPaths() {
        XCTAssertEqual(LaunchItem.resolve("/System/Applications/Calculator.app")?.path, "/System/Applications/Calculator.app")
        XCTAssertEqual(LaunchItem.resolve("~")?.path, NSHomeDirectory())
    }

    func testResolvesBareAppNames() {
        XCTAssertEqual(LaunchItem.resolve("Calculator")?.lastPathComponent, "Calculator.app")
        XCTAssertEqual(LaunchItem.resolve("Calculator.app")?.lastPathComponent, "Calculator.app")
        XCTAssertEqual(LaunchItem.resolve("Terminal")?.path, "/System/Applications/Utilities/Terminal.app")
    }

    func testUnknownTargetsDoNotResolve() {
        XCTAssertNil(LaunchItem.resolve(""))
        XCTAssertNil(LaunchItem.resolve("   "))
        XCTAssertNil(LaunchItem.resolve("/no/such/thing.app"))
        XCTAssertNil(LaunchItem.resolve("No Such App 12345"))
        XCTAssertNil(LaunchItem.resolve(#"C:\Windows\notepad.exe"#))
    }

    // MARK: Names

    func testAppNameDropsTheExtension() {
        let calculator = item("/System/Applications/Calculator.app")
        XCTAssertTrue(calculator.isAvailable)
        XCTAssertFalse(calculator.name.hasSuffix(".app"))
        XCTAssertFalse(calculator.name.isEmpty)
    }

    func testMissingTargetShowsItsPath() {
        let missing = item("/no/such/thing.app")
        XCTAssertFalse(missing.isAvailable)
        XCTAssertEqual(missing.name, "/no/such/thing.app")
        XCTAssertEqual(missing.secondaryText, "")
    }

    func testCustomNameWinsAndBlankFallsBack() {
        XCTAssertEqual(item("https://example.com", name: "Mine").name, "Mine")
        XCTAssertEqual(item("https://example.com", name: "   ").name, "example.com")
    }

    func testRenameStoresOnlyRealCustomNames() {
        var web = item("https://example.com/docs")
        web.rename("Docs")
        XCTAssertEqual(web.entry.name, "Docs")
        web.rename("  example.com ")
        XCTAssertEqual(web.entry.name, "", "the automatic name is not saved as a custom one")
        web.rename("")
        XCTAssertEqual(web.name, "example.com")
    }

    func testSecondaryTextShowsURLsUnchangedAndAbbreviatesHome() {
        XCTAssertEqual(item("https://github.com/a/b").secondaryText, "https://github.com/a/b")
        XCTAssertEqual(item("obsidian://open?vault=x").secondaryText, "obsidian://open?vault=x")
        XCTAssertEqual(item(NSHomeDirectory() + "/Library").secondaryText, "~/Library")
    }

    // MARK: URLs that would look alike

    func testSingleURLIsNamedAfterItsHost() {
        XCTAssertEqual(group([("", "https://github.com/a")]).items.map(\.name), ["github.com"])
    }

    func testURLsOnOneHostGetTheirPath() {
        let names = group([("", "https://github.com/a"), ("", "https://github.com/b/"), ("", "https://example.com")]).items.map(\.name)
        XCTAssertEqual(names, ["github.com/a", "github.com/b", "example.com"])
    }

    func testPathIsShownDecoded() {
        let names = group([("", "https://ko.wikipedia.org/wiki/한국"), ("", "https://ko.wikipedia.org/wiki/서울")]).items.map(\.name)
        XCTAssertEqual(names, ["ko.wikipedia.org/wiki/한국", "ko.wikipedia.org/wiki/서울"])
    }

    func testCustomNamesAreLeftAlone() {
        XCTAssertEqual(group([("Mine", "https://github.com/a"), ("", "https://github.com/b")]).items.map(\.name),
                       ["Mine", "github.com"])
        // A URL whose host clashes with someone's custom name still gets told apart
        XCTAssertEqual(group([("github.com", "https://example.org/x"), ("", "https://github.com/b")]).items.map(\.name),
                       ["github.com", "github.com/b"])
    }

    func testURLsWithoutAPathStayAsTheyAre() {
        XCTAssertEqual(group([("", "https://github.com/"), ("", "https://github.com")]).items.map(\.name),
                       ["github.com", "github.com"])
    }

    func testTellingURLsApartDoesNotChangeWhatIsSaved() {
        let saved = group([("", "https://github.com/a"), ("", "https://github.com/b")]).appGroup
        XCTAssertEqual(saved.apps, [AppEntry(path: "https://github.com/a"), AppEntry(path: "https://github.com/b")])
    }
}
