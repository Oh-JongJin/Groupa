import XCTest
@testable import Groupa

final class SearchTextTests: XCTestCase {
    func testIgnoresCaseAccentsAndWidth() {
        XCTAssertTrue(SearchText.matches("Calculator", "calc"))
        XCTAssertTrue(SearchText.matches("calculator", "CALC"))
        XCTAssertTrue(SearchText.matches("Café", "cafe"))
        XCTAssertTrue(SearchText.matches("Ｃａｌｃ", "calc"), "full-width letters")
        XCTAssertFalse(SearchText.matches("Calculator", "calx"))
        XCTAssertFalse(SearchText.matches("Calculator", ""))
    }

    func testAnchoredMatchesOnlyTheStart() {
        XCTAssertTrue(SearchText.matches("Visual Studio Code", "vis", anchored: true))
        XCTAssertFalse(SearchText.matches("Visual Studio Code", "code", anchored: true))
        XCTAssertTrue(SearchText.matches("Visual Studio Code", "code"))
    }

    func testWholeHangulSyllables() {
        XCTAssertTrue(SearchText.matches("계산기", "계산"))
        XCTAssertTrue(SearchText.matches("계산기", "산기"))
        XCTAssertFalse(SearchText.matches("계산기", "메모"))
    }

    /// Each step of typing 계산 on a two-set keyboard: ㄱ, 계, 곗 (계+ㅅ), 계사, 계산.
    func testHangulWhileItIsBeingTyped() {
        for typed in ["ㄱ", "계", "곗", "계ㅅ", "계사", "계산", "계산ㄱ", "계산기"] {
            XCTAssertTrue(SearchText.matches("계산기", typed, anchored: true), typed)
        }
        XCTAssertFalse(SearchText.matches("계산기", "ㄴ", anchored: true))
        XCTAssertFalse(SearchText.matches("계산기", "계소"))
    }

    func testAFinalConsonantMayStartTheNextSyllable() {
        XCTAssertTrue(SearchText.matches("가방", "갑"), "가 + ㅂ shows as 갑 until the vowel is typed")
        XCTAssertTrue(SearchText.matches("달력", "달ㄹ"))
        XCTAssertTrue(SearchText.matches("갑상선", "값"), "a double final leaves its first half behind")
        XCTAssertFalse(SearchText.matches("가방", "간"))
    }

    func testALoneVowelMatchesInsideASyllable() {
        XCTAssertTrue(SearchText.matches("메모", "ㅁㅔ"))
        XCTAssertFalse(SearchText.matches("메모", "ㅏ"))
    }
}

final class PopupSearchTests: TempConfigTestCase {
    private let calculator = "/System/Applications/Calculator.app"
    private let calendar = "/System/Applications/Calendar.app"
    private let notes = "/System/Applications/Notes.app"
    private let textEdit = "/System/Applications/TextEdit.app"

    private func model(_ groups: [(name: String, paths: [String])]) throws -> PopupModel {
        try writeConfig(groups)
        let model = PopupModel()
        model.reload()
        return model
    }

    private func paths(_ model: PopupModel) -> [String] { model.rows.map(\.item.entry.path) }

    func testWithoutAQueryTheRowsAreTheCurrentGroup() throws {
        let model = try model([("A", [calculator, notes]), ("B", [textEdit])])
        XCTAssertFalse(model.isSearching)
        XCTAssertEqual(paths(model), [calculator, notes])
        XCTAssertTrue(model.rows.allSatisfy { $0.groupName == nil })
        model.query = "   "
        XCTAssertFalse(model.isSearching, "spaces alone are not a search")
    }

    func testSearchLooksInEveryGroupCurrentOneFirst() throws {
        let model = try model([("A", [notes]), ("B", [calculator]), ("C", [calendar])])
        model.groupIndex = 1
        model.query = "https://nothing"
        XCTAssertTrue(model.rows.isEmpty)

        model.query = "/System/Applications"   // matches every path
        XCTAssertEqual(paths(model), [calculator, notes, calendar])
        XCTAssertEqual(model.rows.map(\.groupName), [nil, "A", "C"], "other groups are named")
    }

    func testNamesThatStartWithTheTextComeFirst() throws {
        // A custom name puts the text in the middle of one item and at the start of the other
        try ConfigStore.save(AppConfig(groups: [AppGroup(groupName: "A", apps: [
            AppEntry(name: "My Editor", path: textEdit),
            AppEntry(name: "Editor Two", path: notes),
        ])]))
        let model = PopupModel()
        model.reload()
        model.query = "edit"
        XCTAssertEqual(model.rows.map(\.item.name), ["Editor Two", "My Editor"])
    }

    func testSearchMatchesThePathToo() throws {
        let model = try model([("A", ["https://github.com/Oh-JongJin/Groupa"])])
        model.query = "oh-jongjin"
        XCTAssertEqual(model.rows.count, 1)
    }

    func testTypingSelectsTheFirstResultAndClearingDropsIt() throws {
        let model = try model([("A", [notes, calculator])])
        model.footerSelection = .preferences
        model.query = "calc"
        XCTAssertEqual(model.selection, 0)
        XCTAssertNil(model.footerSelection)
        model.query = "zzzz"
        XCTAssertNil(model.selection, "nothing to select")
        model.query = ""
        XCTAssertNil(model.selection)
        XCTAssertEqual(model.rows.count, 2)
    }

    func testKeyboardMovesThroughTheResultsThenTheFooter() throws {
        let model = try model([("A", [notes, calculator]), ("B", [calendar])])
        model.query = "cal"
        XCTAssertEqual(model.rows.count, 2)
        model.moveSelection(1)
        XCTAssertEqual(model.selection, 1)
        model.moveSelection(1)
        XCTAssertEqual(model.footerSelection, .groupSettings)
    }

    func testNoAddAppButtonWhileSearchingAnEmptyGroup() throws {
        let model = try model([("A", []), ("B", [calculator])])
        XCTAssertEqual(model.footerRows.first, [.addApp])
        model.query = "calc"
        XCTAssertEqual(model.footerRows.first, [.groupSettings, .preferences])
        XCTAssertEqual(model.rows.first?.groupName, "B")
    }

    func testLaunchUsesTheResultOnThatLine() throws {
        let model = try model([("A", [notes, "/no/such/thing.app"])])
        model.query = "thing"
        var closed = false
        model.onClose = { closed = true }
        model.launch(0) // the missing item is line 0 of the results: it beeps and stays open
        XCTAssertFalse(closed)
        model.launch(1) // no such line
        XCTAssertFalse(closed)
    }

    func testReloadClearsTheSearch() throws {
        let model = try model([("A", [notes])])
        model.query = "no"
        model.reload()
        XCTAssertEqual(model.query, "")
        XCTAssertFalse(model.isSearching)
    }

    func testHoverIsIgnoredRightAfterTypingOrMoving() throws {
        let model = try model([("A", [notes, calculator])])
        XCTAssertLessThanOrEqual(model.hoverIgnoredUntil, Date())
        model.query = "n"
        XCTAssertGreaterThan(model.hoverIgnoredUntil, Date())
    }
}
