import SwiftUI

/// Working copy of the config, written back only on Save.
final class EditorModel: ObservableObject {
    @Published var groups: [LaunchGroup]
    @Published var groupIndex: Int {
        didSet { if groupIndex != oldValue { selection = nil } }
    }
    @Published var selection: UUID?
    /// What is in config.json, to tell whether there is anything to save.
    private var saved: [AppGroup]

    /// Throws when config.json can't be read: starting from an empty list instead would let Save
    /// replace the user's file with it.
    init(groupIndex: Int) throws {
        let config = try ConfigStore.load()
        let loaded = config.groups.map(LaunchGroup.init)
        groups = loaded
        saved = config.groups
        self.groupIndex = loaded.indices.contains(groupIndex) ? groupIndex : 0
    }

    var hasUnsavedChanges: Bool {
        groups.map(\.appGroup) != saved
    }

    var items: [LaunchItem] { groups[groupIndex].items }

    var selectedIndex: Int? {
        guard let selection else { return nil }
        return items.firstIndex { $0.id == selection }
    }

    // MARK: Groups

    func addGroup() {
        groups.append(LaunchGroup(name: "Group \(groups.count + 1)"))
        groupIndex = groups.count - 1
    }

    func deleteGroup() {
        guard groups.count > 1 else { return }
        let message = String(format: L("그룹 '%@'을(를) 삭제하시겠습니까?", "Delete group '%@'?"), groups[groupIndex].name)
        guard Dialogs.confirm(message) else { return }
        let removed = groupIndex
        // Move the selection first so nothing reads the removed index.
        groupIndex = removed > 0 ? removed - 1 : 0
        groups.remove(at: removed)
        selection = nil
    }

    // MARK: Items

    /// Appends entries and selects the last one added.
    func add(paths: [String]) {
        guard !paths.isEmpty else { return }
        let newItems = paths.map { LaunchItem(entry: AppEntry(path: $0)) }
        groups[groupIndex].items.append(contentsOf: newItems)
        groups[groupIndex].disambiguateURLNames()
        selection = newItems.last?.id
    }

    func addFromPanel(folders: Bool) {
        let panel = NSOpenPanel()
        panel.canChooseFiles = !folders
        panel.canChooseDirectories = folders
        panel.allowsMultipleSelection = true
        panel.treatsFilePackagesAsDirectories = false
        if !folders {
            panel.directoryURL = URL(fileURLWithPath: "/Applications")
        }
        guard panel.runModal() == .OK else { return }
        add(paths: panel.urls.map(\.path))
    }

    func addURL() {
        guard let input = Dialogs.prompt(
            title: L("URL 입력", "Enter URL"),
            message: L("URL을 입력하세요 (https://...)", "Enter URL (https://...)"),
            initial: "https://") else { return }
        var text = input.trimmingCharacters(in: .whitespaces)
        if text.isEmpty || text == "https://" { return }
        if !text.contains("://") { text = "https://" + text }
        add(paths: [text])
    }

    func renameSelected() {
        guard let index = selectedIndex else { return }
        guard let input = Dialogs.prompt(
            title: L("이름 변경", "Rename"),
            message: L("표시할 이름을 입력하세요 (비우면 자동)", "Enter display name (leave empty for auto)"),
            initial: items[index].name) else { return }
        groups[groupIndex].items[index].rename(input)
    }

    func removeSelected() {
        guard let index = selectedIndex else { return }
        groups[groupIndex].items.remove(at: index)
        let remaining = items
        selection = remaining.isEmpty ? nil : remaining[min(index, remaining.count - 1)].id
    }

    func moveSelected(_ delta: Int) {
        guard let index = selectedIndex else { return }
        let target = index + delta
        guard items.indices.contains(target) else { return }
        groups[groupIndex].items.swapAt(index, target)
    }

    func move(from source: IndexSet, to destination: Int) {
        groups[groupIndex].items.move(fromOffsets: source, toOffset: destination)
    }

    func save() -> Bool {
        do {
            let current = groups.map(\.appGroup)
            try ConfigStore.save(AppConfig(groups: current))
            saved = current
            return true
        } catch {
            Dialogs.error(error.localizedDescription)
            return false
        }
    }
}

struct EditorView: View {
    @ObservedObject var model: EditorModel
    let onClose: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            caption(L("그룹", "Group"))
            HStack(spacing: 8) {
                Dropdown(selection: $model.groupIndex, options: model.groups.indices.map { index in
                    (index, model.groups[index].name.isEmpty ? " " : model.groups[index].name)
                })
                Button(L("그룹 추가", "Add Group")) { model.addGroup() }
                Button(L("그룹 삭제", "Delete Group")) { model.deleteGroup() }
                    .disabled(model.groups.count <= 1)
            }
            .padding(.bottom, 12)

            caption(L("그룹 이름", "Group Name"))
            TextField("", text: $model.groups[model.groupIndex].name)
                .textFieldStyle(.roundedBorder)
                .padding(.bottom, 12)

            HStack(alignment: .bottom) {
                caption(L("등록된 앱 목록", "Registered Apps"))
                Spacer()
                Text(L("끌어서 순서 변경", "Drag to reorder"))
                    .font(.caption)
                    .foregroundStyle(.tertiary)
                    .padding(.bottom, 6)
            }

            list
                .padding(.bottom, 12)

            HStack(spacing: 8) {
                Menu(L("추가", "Add")) {
                    Button(L("앱 또는 파일…", "App or file…")) { model.addFromPanel(folders: false) }
                    Button(L("폴더…", "Folder…")) { model.addFromPanel(folders: true) }
                    Button("URL…") { model.addURL() }
                }
                .fixedSize()
                Spacer()
                Button(L("이름 변경", "Rename")) { model.renameSelected() }
                    .disabled(model.selectedIndex == nil)
                Button(L("삭제", "Remove")) { model.removeSelected() }
                    .disabled(model.selectedIndex == nil)
            }
            .padding(.bottom, 16)

            HStack(spacing: 8) {
                Spacer()
                Button(L("저장", "Save")) {
                    if model.save() { onClose() }
                }
                .keyboardShortcut(.defaultAction)
                // Esc is handled by the app delegate: it closes like the window's close button,
                // which asks first when there are unsaved changes.
                Button(L("취소", "Cancel"), action: onClose)
            }
        }
        .padding(20)
        .frame(minWidth: 400, minHeight: 350)
    }

    private func caption(_ text: String) -> some View {
        Text(text)
            .font(.caption)
            .foregroundStyle(.secondary)
            .padding(.bottom, 6)
    }

    private var list: some View {
        List(selection: $model.selection) {
            ForEach(model.items) { item in
                HStack(spacing: 10) {
                    Image(nsImage: item.icon)
                        .resizable()
                        .frame(width: 20, height: 20)
                    VStack(alignment: .leading, spacing: 1) {
                        Text(item.name)
                            .lineLimit(1)
                        if !item.secondaryText.isEmpty {
                            Text(item.secondaryText)
                                .font(.caption)
                                .foregroundStyle(.secondary)
                                .lineLimit(1)
                                .truncationMode(.middle)
                        }
                    }
                }
                .padding(.vertical, 2)
                .opacity(item.isAvailable ? 1 : 0.5)
                .help(item.entry.path)
                .tag(item.id)
            }
            .onMove { model.move(from: $0, to: $1) }
        }
        .contextMenu(forSelectionType: UUID.self) { ids in
            if let id = ids.first {
                Button(L("이름 변경", "Rename")) { model.selection = id; model.renameSelected() }
                Button(L("위로 이동", "Move up")) { model.selection = id; model.moveSelected(-1) }
                Button(L("아래로 이동", "Move down")) { model.selection = id; model.moveSelected(1) }
                Divider()
                Button(L("삭제", "Remove")) { model.selection = id; model.removeSelected() }
            }
        } primaryAction: { ids in
            if let id = ids.first {
                model.selection = id
                model.renameSelected()
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color(nsColor: .separatorColor)))
        .clipShape(RoundedRectangle(cornerRadius: 6))
    }
}
