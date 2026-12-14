import XCTest
@testable import Groupa

final class UpdateCheckerTests: XCTestCase {
    func testVersionNumbers() {
        XCTAssertEqual(UpdateChecker.numbers("v1.4.2"), [1, 4, 2])
        XCTAssertEqual(UpdateChecker.numbers("V1.4.2"), [1, 4, 2])
        XCTAssertEqual(UpdateChecker.numbers(" 1.5 \n"), [1, 5, 0])
        XCTAssertEqual(UpdateChecker.numbers("1.5.4.9"), [1, 5, 4], "a fourth number is ignored")
        XCTAssertNil(UpdateChecker.numbers("v1.5.0-beta"))
        XCTAssertNil(UpdateChecker.numbers("nightly"))
        XCTAssertNil(UpdateChecker.numbers("1"))
        XCTAssertNil(UpdateChecker.numbers("1.-2.3"))
        XCTAssertNil(UpdateChecker.numbers(""))
    }

    func testIsNewer() {
        XCTAssertTrue(UpdateChecker.isNewer("1.5.5", than: "1.5.4"))
        XCTAssertTrue(UpdateChecker.isNewer("1.5.10", than: "1.5.9"), "numbers, not text")
        XCTAssertTrue(UpdateChecker.isNewer("2.0.0", than: "1.99.99"))
        XCTAssertTrue(UpdateChecker.isNewer("v1.6", than: "1.5.9"))
        XCTAssertFalse(UpdateChecker.isNewer("1.5.4", than: "1.5.4"))
        XCTAssertFalse(UpdateChecker.isNewer("1.5", than: "1.5.0"))
        XCTAssertFalse(UpdateChecker.isNewer("1.5.3", than: "1.5.4"))
        XCTAssertFalse(UpdateChecker.isNewer("garbage", than: "1.5.4"))
        XCTAssertFalse(UpdateChecker.isNewer("1.5.5", than: "garbage"))
    }

    private func release(tag: String = "v1.5.5", draft: Bool = false, prerelease: Bool = false,
                         assets: [String] = ["Groupa_v1.5.5_Windows.zip", "Groupa_v1.5.5_macOS.zip"],
                         htmlURL: String? = "https://github.com/Oh-JongJin/Groupa/releases/tag/v1.5.5") -> Data {
        var object: [String: Any] = ["tag_name": tag, "draft": draft, "prerelease": prerelease,
                                     "assets": assets.map { ["name": $0] }]
        if let htmlURL { object["html_url"] = htmlURL }
        return try! JSONSerialization.data(withJSONObject: object)
    }

    func testParsesAUsableRelease() {
        let parsed = UpdateChecker.parse(release())
        XCTAssertEqual(parsed?.version, "1.5.5")
        XCTAssertEqual(parsed?.url.absoluteString, "https://github.com/Oh-JongJin/Groupa/releases/tag/v1.5.5")
    }

    func testIgnoresDraftsAndPrereleases() {
        XCTAssertNil(UpdateChecker.parse(release(draft: true)))
        XCTAssertNil(UpdateChecker.parse(release(prerelease: true)))
    }

    func testWaitsForTheMacZip() {
        XCTAssertNil(UpdateChecker.parse(release(assets: ["Groupa_v1.5.5_Windows.zip"])))
        XCTAssertNil(UpdateChecker.parse(release(assets: [])))
    }

    func testIgnoresTagsThatAreNotVersions() {
        XCTAssertNil(UpdateChecker.parse(release(tag: "v1.6.0-beta")))
        XCTAssertNil(UpdateChecker.parse(release(tag: "latest")))
    }

    func testOnlyOpensPagesOfThisRepository() {
        let elsewhere = UpdateChecker.parse(release(htmlURL: "https://example.com/evil"))
        XCTAssertEqual(elsewhere?.url.absoluteString, "https://github.com/Oh-JongJin/Groupa/releases/latest")
        let missing = UpdateChecker.parse(release(htmlURL: nil))
        XCTAssertEqual(missing?.url.absoluteString, "https://github.com/Oh-JongJin/Groupa/releases/latest")
    }

    func testRejectsThingsThatAreNotAReleaseObject() {
        XCTAssertNil(UpdateChecker.parse(Data("[]".utf8)))
        XCTAssertNil(UpdateChecker.parse(Data("not json".utf8)))
        XCTAssertNil(UpdateChecker.parse(Data(#"{"tag_name":"v1.5.5"}"#.utf8)), "no asset list")
    }
}
