import AppKit

final class PopupModel: ObservableObject {
    struct PendingUndo {
        let item: LaunchItem
        let index: Int
        let groupIndex: Int
    }

    @Published private(set) var groups: [LaunchGroup] = []
    @Published var groupIndex = 0 {
        didSet { if groupIndex != oldValue { selection = nil } }
    }
    /// Index of the highlighted item in the current group.
    @Published var selection: Int?
    @Published private(set) var loadError: String?
    @Published private(set) var pendingUndo: PendingUndo?
    /// A newer release to offer at the bottom of the popup (set by the app delegate).
    @Published var update: UpdateChecker.Release?
    /// Set while the global hotkey is enabled but could not be registered (set by the app delegate).
    @Published var hotkeyProblem: String?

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

    func reload() {
        do {
            groups = try ConfigStore.load().groups.map(LaunchGroup.init)
            loadError = nil
        } catch {
            groups = []
            loadError = error.localizedDescription
        }
        if !groups.indices.contains(groupIndex) { groupIndex = 0 }
        selection = nil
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

    func moveSelection(_ delta: Int) {
        let count = items.count
        guard count > 0 else { return }
        if let current = selection {
            selection = (current + delta + count) % count
        } else {
            selection = delta > 0 ? 0 : count - 1
        }
    }

    func switchGroup(_ delta: Int) {
        guard groups.count > 1 else { return }
        groupIndex = (groupIndex + delta + groups.count) % groups.count
    }

    func launchSelection() {
        if let selection { launch(selection) }
    }

    func launch(_ index: Int) {
        guard items.indices.contains(index) else { return }
        guard let url = items[index].url else {
            NSSound.beep()
            return
        }
        onClose()
        if !NSWorkspace.shared.open(url) {
            Dialogs.error(L("실행 실패", "Failed to launch") + ": " + items[index].name)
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
