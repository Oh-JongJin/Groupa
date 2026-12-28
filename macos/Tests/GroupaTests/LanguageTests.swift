import XCTest
@testable import Groupa

/// The preferences window shows the language picked in it before it is saved, so a text can be
/// asked for in a language without changing the one the app speaks.
final class LanguageTests: XCTestCase {
    private var forcedBefore: String?
    private var systemBefore: (() -> [String])!

    override func setUp() {
        super.setUp()
        forcedBefore = Lang.forced
        systemBefore = Lang.system
    }

    override func tearDown() {
        Lang.forced = forcedBefore
        Lang.system = systemBefore
        super.tearDown()
    }

    func testATextInAGivenLanguage() {
        Lang.forced = "ko"
        XCTAssertEqual(L("저장", "Save", language: "en"), "Save")
        XCTAssertEqual(L("저장", "Save", language: "ko"), "저장")
        Lang.forced = "en"
        XCTAssertEqual(L("저장", "Save", language: "ko"), "저장")
        XCTAssertEqual(L("저장", "Save", language: "en"), "Save")
    }

    func testAskingDoesNotChangeWhatTheAppSpeaks() {
        Lang.forced = "ko"
        _ = L("저장", "Save", language: "en")
        XCTAssertEqual(Lang.forced, "ko")
        XCTAssertEqual(L("저장", "Save"), "저장")
    }

    func testSystemFollowsTheMacNotTheApp() {
        Lang.forced = "en" // the app was set to English; "System" in the window means the Mac's language
        Lang.system = { ["ko-KR", "en-US"] }
        XCTAssertEqual(L("저장", "Save", language: "system"), "저장")
        Lang.system = { ["en-US", "ko-KR"] }
        XCTAssertEqual(L("저장", "Save", language: "system"), "Save")
        Lang.system = { ["ja-JP"] }
        XCTAssertEqual(L("저장", "Save", language: "system"), "Save", "anything but Korean reads English")
        Lang.system = { [] }
        XCTAssertEqual(L("저장", "Save", language: "system"), "Save")
    }

    func testTheAppFollowsTheMacUntilALanguageIsForced() {
        Lang.system = { ["ko-KR"] }
        Lang.forced = nil
        XCTAssertEqual(L("저장", "Save"), "저장")
        Lang.forced = "en"
        XCTAssertEqual(L("저장", "Save"), "Save")
        Lang.system = { ["en-US"] }
        Lang.forced = "ko"
        XCTAssertEqual(L("저장", "Save"), "저장")
    }
}
