import XCTest
@testable import Groupa

final class EditorModelTests: TempConfigTestCase {
    private let apps = ["/System/Applications/Calculator.app", "/System/Applications/TextEdit.app", "/System/Applications/Notes.app"]

    func testRefusesToOpenOnAnUnreadableConfig() throws {
        let broken = "{ oops"
        try writeRawConfig(broken)
        XCTAssertThrowsError(try EditorModel(groupIndex: 0))
        XCTAssertEqual(try String(contentsOf: ConfigStore.configURL, encoding: .utf8), broken)
    }

    func testOpensOnTheRequestedGroupOrTheFirst() throws {
        try writeConfig([("A", apps), ("B", [])])
        XCTAssertEqual(try EditorModel(groupIndex: 1).groupIndex, 1)
        XCTAssertEqual(try EditorModel(groupIndex: 7).groupIndex, 0)
    }

    func testFreshEditorHasNothingToSave() throws {
        try writeConfig([("A", apps)])
        XCTAssertFalse(try EditorModel(groupIndex: 0).hasUnsavedChanges)
    }

    func testEveryKindOfEditCountsAsAChange() throws {
        try writeConfig([("A", apps)])

        var model = try EditorModel(groupIndex: 0)
        model.addGroup()
        XCTAssertTrue(model.hasUnsavedChanges)
        XCTAssertEqual(model.groupIndex, 1, "the new group is shown")

        model = try EditorModel(groupIndex: 0)
        model.groups[0].name = "Renamed"
        XCTAssertTrue(model.hasUnsavedChanges)
        model.groups[0].name = "A"
        XCTAssertFalse(model.hasUnsavedChanges, "changing it back leaves nothing to save")

        model = try EditorModel(groupIndex: 0)
        model.add(paths: ["https://example.com"])
        XCTAssertTrue(model.hasUnsavedChanges)

        model = try EditorModel(groupIndex: 0)
        model.selection = model.items[0].id
        model.moveSelected(1)
        XCTAssertTrue(model.hasUnsavedChanges)

        model = try EditorModel(groupIndex: 0)
        model.selection = model.items[0].id
        model.removeSelected()
        XCTAssertTrue(model.hasUnsavedChanges)
    }

    func testSaveWritesTheFileAndClearsTheChange() throws {
        try writeConfig([("A", apps)])
        let model = try EditorModel(groupIndex: 0)
        model.add(paths: ["https://example.com"])
        XCTAssertTrue(model.save())
        XCTAssertFalse(model.hasUnsavedChanges)
        XCTAssertEqual(try savedPaths(), [apps + ["https://example.com"]])
    }

    func testAddSelectsTheLastNewItemAndTellsURLsApart() throws {
        try writeConfig([("A", ["https://github.com/a"])])
        let model = try EditorModel(groupIndex: 0)
        model.add(paths: ["https://github.com/b"])
        XCTAssertEqual(model.items.map(\.name), ["github.com/a", "github.com/b"])
        XCTAssertEqual(model.selectedIndex, 1)
        model.add(paths: [])
        XCTAssertEqual(model.items.count, 2)
    }

    func testRemoveSelectsTheNeighbour() throws {
        try writeConfig([("A", apps)])
        let model = try EditorModel(groupIndex: 0)
        model.selection = model.items[2].id
        model.removeSelected()
        XCTAssertEqual(model.selectedIndex, 1, "the last one was removed: the new last is selected")
        model.removeSelected()
        model.removeSelected()
        XCTAssertTrue(model.items.isEmpty)
        XCTAssertNil(model.selection)
        model.removeSelected() // nothing selected: harmless
    }

    func testMoveSelectedStopsAtTheEnds() throws {
        try writeConfig([("A", apps)])
        let model = try EditorModel(groupIndex: 0)
        model.selection = model.items[0].id
        model.moveSelected(-1)
        XCTAssertEqual(model.items.map(\.entry.path), apps)
        model.moveSelected(1)
        model.moveSelected(1)
        model.moveSelected(1)
        XCTAssertEqual(model.items.map(\.entry.path), [apps[1], apps[2], apps[0]])
        XCTAssertEqual(model.selectedIndex, 2, "the selection follows the item")
    }

    func testSwitchingGroupsClearsTheSelection() throws {
        try writeConfig([("A", apps), ("B", apps)])
        let model = try EditorModel(groupIndex: 0)
        model.selection = model.items[0].id
        model.groupIndex = 1
        XCTAssertNil(model.selection)
    }
}
