import AppKit

final class PopupModel: ObservableObject {
    struct PendingUndo {
        let item: LaunchItem
        let index: Int
        let groupIndex: Int
    }

    @Published private(set) var groups: [LaunchGroup] = []
    /// Buttons below the app list that ↑/↓ also reach, in their order on screen.
    enum FooterStop: Equatable {
        case addApp, undo, groupSettings, preferences, hotkey, update
    }

    @Published var groupIndex = 0 {
        didSet {
            guard groupIndex != oldValue else { return }
            selection = nil
            footerSelection = nil
            clearUndo() // an undo only applies to the group it was made in
        }
    }
    /// Index of the highlighted item in the current group.
    @Published var selection: Int? {
        didSet { if selection != nil { footerSelection = nil } }
    }
    /// The footer button highlighted from the keyboard (never at the same time as an item).
    @Published var footerSelection: FooterStop? {
        didSet { if footerSelection != nil { selection = nil } }
    }
    @Published private(set) var loadError: String?
    @Published private(set) var pendingUndo: PendingUndo?
    /// A newer release to offer at the bottom of the popup (set by the app delegate).
    @Published var update: UpdateChecker.Release?
    /// Set while the global hotkey is enabled but could not be registered (set by the app delegate).
    @Published var hotkeyProblem: String?

    /// What is typed while the popup is open. Not empty: the list shows the matches from every group.
    @Published var query = "" {
        didSet {
            guard query != oldValue else { return }
            footerSelection = nil
            // The best match is ready for Enter
            selection = isSearching && !rows.isEmpty ? 0 : nil
            ignoreHover()
        }
    }
    /// The (mostly invisible) text field that receives the typing; the app delegate keeps it focused.
    weak var searchField: NSTextField?
    /// Rows moving under a resting mouse pointer report a hover; until this time that is not the user.
    private(set) var hoverIgnoredUntil = Date.distantPast

    /// Item being dragged to reorder.
    var draggingID: UUID?
    private var undoTimer: DispatchWorkItem?

    var onClose: () -> Void = {}
    var onOpenEditor: (Int) -> Void = { _ in }
    var onOpenPreferences: () -> Void = {}
    var onOpenUpdate: (UpdateChecker.Release) -> Void = { _ in }

    var items: [LaunchItem] {
        groups.indices.contains(groupIndex) ? groups[groupIndex].items : []
    }

    /// A line of the list: an item, and the name of its group when it comes from another one (search).
    struct Row: Identifiable {
        let item: LaunchItem
        let groupName: String?
        var id: UUID { item.id }
    }

    private var searchText: String { query.trimmingCharacters(in: .whitespaces) }
    var isSearching: Bool { !searchText.isEmpty }

    /// The current group's items, or while searching the matches from every group: names that start
    /// with the text first, then names or paths that contain it; the current group before the others.
    var rows: [Row] {
        guard isSearching else { return items.map { Row(item: $0, groupName: nil) } }
        let needle = searchText
        var starting: [Row] = []
        var containing: [Row] = []
        let order = [groupIndex] + groups.indices.filter { $0 != groupIndex }
        for index in order where groups.indices.contains(index) {
            let groupName = index == groupIndex ? nil : groups[index].name
            for item in groups[index].items {
                let row = Row(item: item, groupName: groupName)
                if SearchText.matches(item.name, needle, anchored: true) {
                    starting.append(row)
                } else if SearchText.matches(item.name, needle) || SearchText.matches(item.entry.path, needle) {
                    containing.append(row)
                }
            }
        }
        return starting + containing
    }

    func ignoreHover(for seconds: TimeInterval = 0.4) {
        hoverIgnoredUntil = Date().addingTimeInterval(seconds)
    }

    func reload() {
        do {
            groups = try ConfigStore.load().groups.map(LaunchGroup.init)
            loadError = nil
        } catch {
            groups = []
            loadError = error.localizedDescription
        }
        if !groups.indices.contains(groupIndex) { groupIndex = 0 }
        query = ""
        selection = nil
        footerSelection = nil
        draggingID = nil
        clearUndo()
    }

    private func persist() {
        do {
            try ConfigStore.save(AppConfig(groups: groups.map(\.appGroup)))
        } catch {
            NSSound.beep()
        }
    }

    // MARK: - Navigation and launch

    /// The rows of footer buttons on screen right now, top to bottom. The footer's two buttons share one
    /// row (←/→ move between them); the undo bar replaces that row while it is shown.
    var footerRows: [[FooterStop]] {
        var rows: [[FooterStop]] = []
        if loadError == nil && !isSearching && items.isEmpty { rows.append([.addApp]) }
        rows.append(pendingUndo != nil ? [.undo] : [.groupSettings, .preferences])
        if hotkeyProblem != nil { rows.append([.hotkey]) }
        if update != nil { rows.append([.update]) }
        return rows
    }

    /// ↑/↓: each app, then the rows of buttons below them. Stops at the first and last rows instead of wrapping.
    func moveSelection(_ delta: Int) {
        // ↓ on 그룹 설정 goes across to 환경 설정 first; the row below comes after that
        if delta > 0 && footerSelection == .groupSettings {
            footerSelection = .preferences
            return
        }
        let footer = footerRows
        let itemCount = rows.count
        let count = itemCount + footer.count
        guard count > 0 else { return }
        ignoreHover() // the list may scroll under the mouse pointer
        let current: Int? = selection ?? footerSelection.flatMap { stop in
            footer.firstIndex { $0.contains(stop) }.map { itemCount + $0 }
        }
        let next = current.map { $0 + delta } ?? (delta > 0 ? 0 : count - 1)
        guard (0..<count).contains(next) else { return }
        if next < itemCount {
            selection = next
        } else {
            footerSelection = footer[next - itemCount].first
        }
    }

    /// ←/→ while the footer row is highlighted: move between its two buttons, nothing past either end.
    /// False when not on that row, so the caller switches groups instead.
    func moveWithinFooterRow(_ delta: Int) -> Bool {
        guard footerSelection == .groupSettings || footerSelection == .preferences else { return false }
        footerSelection = delta > 0 ? .preferences : .groupSettings
        return true
    }

    /// Enter on a highlighted footer button does what clicking it does.
    func activateFooterSelection() {
        switch footerSelection {
        case .addApp, .groupSettings: onOpenEditor(groupIndex)
        case .undo: undoDelete()
        case .preferences, .hotkey: onOpenPreferences()
        case .update: if let update { onOpenUpdate(update) }
        case nil: break
        }
    }

    func switchGroup(_ delta: Int) {
        guard groups.count > 1 else { return }
        groupIndex = (groupIndex + delta + groups.count) % groups.count
    }

    func launchSelection() {
        if let selection {
            launch(selection)
        } else {
            activateFooterSelection()
        }
    }

    /// Opens the item on that line of the list (a search result while searching).
    func launch(_ index: Int) {
        let rows = self.rows
        guard rows.indices.contains(index) else { return }
        let item = rows[index].item
        guard let url = item.url else {
            NSSound.beep()
            return
        }
        onClose()
        if !NSWorkspace.shared.open(url) {
            Dialogs.error(L("실행 실패", "Failed to launch") + ": " + item.name)
        }
    }

    // MARK: - Quick delete with undo

    func delete(_ id: UUID) {
        guard groups.indices.contains(groupIndex),
              let index = groups[groupIndex].items.firstIndex(where: { $0.id == id }) else { return }
        let item = groups[groupIndex].items.remove(at: index)
        selection = nil
        persist()

        pendingUndo = PendingUndo(item: item, index: index, groupIndex: groupIndex)
        undoTimer?.cancel()
        let timer = DispatchWorkItem { [weak self] in self?.clearUndo() }
        undoTimer = timer
        DispatchQueue.main.asyncAfter(deadline: .now() + 6, execute: timer)
    }

    func undoDelete() {
        guard let undo = pendingUndo else { return }
        clearUndo()
        guard undo.groupIndex == groupIndex, groups.indices.contains(undo.groupIndex) else { return }
        let index = min(undo.index, groups[undo.groupIndex].items.count)
        groups[undo.groupIndex].items.insert(undo.item, at: index)
        persist()
    }

    private func clearUndo() {
        undoTimer?.cancel()
        undoTimer = nil
        pendingUndo = nil
        if footerSelection == .undo { footerSelection = nil } // the bar is gone
    }

    // MARK: - Drag to reorder

    /// Moves the dragged item to the position of the item it is hovering over.
    func moveDragged(onto targetID: UUID) {
        guard let draggingID, draggingID != targetID, groups.indices.contains(groupIndex),
              let from = groups[groupIndex].items.firstIndex(where: { $0.id == draggingID }),
              let to = groups[groupIndex].items.firstIndex(where: { $0.id == targetID }) else { return }
        groups[groupIndex].items.move(fromOffsets: IndexSet(integer: from), toOffset: to > from ? to + 1 : to)
        selection = to
    }

    func endDrag() {
        guard draggingID != nil else { return }
        draggingID = nil
        persist()
    }
}
