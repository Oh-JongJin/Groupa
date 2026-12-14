import XCTest
@testable import Groupa

final class PopupModelTests: TempConfigTestCase {
    private func model(_ groups: [(name: String, paths: [String])]) throws -> PopupModel {
        try writeConfig(groups)
        let model = PopupModel()
        model.reload()
        return model
    }

    private let apps = ["/System/Applications/Calculator.app", "/System/Applications/TextEdit.app", "/System/Applications/Notes.app"]

    // MARK: Loading

    func testReloadReadsTheGroups() throws {
        let model = try model([("A", apps), ("B", [])])
        XCTAssertEqual(model.groups.map(\.name), ["A", "B"])
        XCTAssertEqual(model.items.count, 3)
        XCTAssertNil(model.loadError)
        XCTAssertNil(model.selection)
    }

    func testUnreadableConfigShowsAnErrorInsteadOfItems() throws {
        try writeRawConfig("{ oops")
        let model = PopupModel()
        model.reload()
        XCTAssertNotNil(model.loadError)
        XCTAssertTrue(model.items.isEmpty)
        // The footer is still reachable, but there is no "Add app" button to land on
        XCTAssertEqual(model.footerRows, [[.groupSettings, .preferences]])
    }

    func testReloadFallsBackToTheFirstGroupWhenTheCurrentOneIsGone() throws {
        let model = try model([("A", apps), ("B", apps)])
        model.groupIndex = 1
        try writeConfig([("A", apps)])
        model.reload()
        XCTAssertEqual(model.groupIndex, 0)
    }

    // MARK: Moving with the keyboard

    func testDownGoesThroughTheAppsThenTheFooterAndStops() throws {
        let model = try model([("A", Array(apps.prefix(2)))])
        var trail: [String] = []
        for _ in 0..<6 {
            model.moveSelection(1)
            trail.append(model.selection.map(String.init) ?? String(describing: model.footerSelection!))
        }
        XCTAssertEqual(trail, ["0", "1", "groupSettings", "preferences", "preferences", "preferences"])
    }

    func testUpFromNothingStartsAtTheBottomAndStopsAtTheTop() throws {
        let model = try model([("A", Array(apps.prefix(2)))])
        model.moveSelection(-1)
        XCTAssertEqual(model.footerSelection, .groupSettings)
        model.moveSelection(-1)
        XCTAssertEqual(model.selection, 1)
        model.moveSelection(-1)
        model.moveSelection(-1)
        XCTAssertEqual(model.selection, 0, "does not wrap around")
    }

    func testLeftAndRightMoveBetweenTheFooterButtonsOnly() throws {
        let model = try model([("A", apps)])
        XCTAssertFalse(model.moveWithinFooterRow(1), "not on the footer: the caller switches groups")
        model.footerSelection = .groupSettings
        XCTAssertTrue(model.moveWithinFooterRow(1))
        XCTAssertEqual(model.footerSelection, .preferences)
        XCTAssertTrue(model.moveWithinFooterRow(1))
        XCTAssertEqual(model.footerSelection, .preferences)
        XCTAssertTrue(model.moveWithinFooterRow(-1))
        XCTAssertEqual(model.footerSelection, .groupSettings)
    }

    func testEmptyGroupOffersAddApp() throws {
        let model = try model([("A", [])])
        XCTAssertEqual(model.footerRows.first, [.addApp])
        model.moveSelection(1)
        XCTAssertEqual(model.footerSelection, .addApp)
    }

    func testExtraRowsAppearInOrder() throws {
        let model = try model([("A", apps)])
        model.hotkeyProblem = "problem"
        model.update = UpdateChecker.Release(version: "9.9.9", url: URL(string: "https://example.com")!)
        XCTAssertEqual(model.footerRows, [[.groupSettings, .preferences], [.hotkey], [.update]])
    }

    func testSelectingAnItemClearsTheFooterHighlightAndBack() throws {
        let model = try model([("A", apps)])
        model.footerSelection = .preferences
        model.selection = 1
        XCTAssertNil(model.footerSelection)
        model.footerSelection = .groupSettings
        XCTAssertNil(model.selection)
    }

    func testSwitchGroupWrapsAndClearsTheSelection() throws {
        let model = try model([("A", apps), ("B", apps), ("C", apps)])
        model.selection = 2
        model.switchGroup(1)
        XCTAssertEqual(model.groupIndex, 1)
        XCTAssertNil(model.selection)
        model.switchGroup(1)
        model.switchGroup(1)
        XCTAssertEqual(model.groupIndex, 0)
        model.switchGroup(-1)
        XCTAssertEqual(model.groupIndex, 2)
    }

    func testSwitchGroupDoesNothingWithOneGroup() throws {
        let model = try model([("A", apps)])
        model.switchGroup(1)
        XCTAssertEqual(model.groupIndex, 0)
    }

    func testLaunchingSomethingThatIsNotThereIsHarmless() throws {
        let model = try model([("A", ["/no/such/thing.app"])])
        var closed = false
        model.onClose = { closed = true }
        model.launch(5)   // out of range
        model.launch(0)   // not available: beeps, stays open
        XCTAssertFalse(closed)
    }

    // MARK: Removing with undo

    func testDeleteSavesAndOffersUndo() throws {
        let model = try model([("A", apps)])
        model.delete(model.items[1].id)
        XCTAssertEqual(try savedPaths(), [[apps[0], apps[2]]])
        XCTAssertEqual(model.pendingUndo?.index, 1)
        XCTAssertEqual(model.footerRows.first, [.undo], "the undo bar replaces the footer buttons")
    }

    func testUndoPutsTheItemBackWhereItWas() throws {
        let model = try model([("A", apps)])
        model.delete(model.items[0].id)
        model.undoDelete()
        XCTAssertEqual(try savedPaths(), [apps])
        XCTAssertNil(model.pendingUndo)
    }

    func testOnlyTheLastDeleteCanBeUndone() throws {
        let model = try model([("A", apps)])
        model.delete(model.items[0].id)
        model.delete(model.items[0].id)
        model.undoDelete()
        XCTAssertEqual(try savedPaths(), [[apps[1], apps[2]]])
    }

    func testSwitchingGroupsDropsTheUndo() throws {
        let model = try model([("A", apps), ("B", apps)])
        model.delete(model.items[1].id)
        model.footerSelection = .undo
        model.switchGroup(1)
        XCTAssertNil(model.pendingUndo)
        XCTAssertNil(model.footerSelection)
        model.undoDelete()
        XCTAssertEqual(try savedPaths(), [[apps[0], apps[2]], apps], "nothing comes back in the wrong group")
    }

    func testUndoWithNothingToUndoIsHarmless() throws {
        let model = try model([("A", apps)])
        model.undoDelete()
        XCTAssertEqual(try savedPaths(), [apps])
    }

    // MARK: Dragging to reorder

    func testDragMovesTheItemAndSavesWhenItEnds() throws {
        let model = try model([("A", apps)])
        model.draggingID = model.items[0].id
        model.moveDragged(onto: model.items[2].id)
        XCTAssertEqual(model.items.map(\.entry.path), [apps[1], apps[2], apps[0]])
        XCTAssertEqual(try savedPaths(), [apps], "not saved while still dragging")
        model.endDrag()
        XCTAssertEqual(try savedPaths(), [[apps[1], apps[2], apps[0]]])
    }

    func testDragUpwards() throws {
        let model = try model([("A", apps)])
        model.draggingID = model.items[2].id
        model.moveDragged(onto: model.items[0].id)
        XCTAssertEqual(model.items.map(\.entry.path), [apps[2], apps[0], apps[1]])
    }

    func testEndDragWithoutADragWritesNothing() throws {
        let model = try model([("A", apps)])
        try writeConfig([("Changed elsewhere", [])])
        model.endDrag()
        XCTAssertEqual(try ConfigStore.load().groups.map(\.groupName), ["Changed elsewhere"])
    }
}
