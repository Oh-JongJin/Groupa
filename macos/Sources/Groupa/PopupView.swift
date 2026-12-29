import SwiftUI

struct PopupView: View {
    @ObservedObject var model: PopupModel

    private let rowHeight: CGFloat = 34
    private let maxListHeight: CGFloat = 408

    var body: some View {
        VStack(spacing: 0) {
            header
            searchRow
            Divider()
            content
            Divider()
            if let undo = model.pendingUndo {
                undoBar(undo)
            } else {
                footer
            }
            if let problem = model.hotkeyProblem {
                Divider()
                hotkeyRow(problem)
            }
            if let update = model.update {
                Divider()
                updateRow(update)
            }
        }
        .frame(width: Self.width)
    }

    /// Wide enough for four groups with their default names as tabs.
    static let width: CGFloat = 320

    /// Typing goes to this field whenever the popup is open; it only takes up room once there is
    /// something in it.
    private var searchRow: some View {
        HStack(spacing: 6) {
            Image(systemName: "magnifyingglass")
                .foregroundStyle(.secondary)
            SearchField(model: model)
            Button { model.query = "" } label: {
                Image(systemName: "xmark.circle.fill")
                    .foregroundStyle(.secondary)
            }
            .buttonStyle(.plain)
            .help(L("검색 지우기", "Clear search"))
        }
        .font(.callout)
        .padding(.horizontal, 14)
        .frame(height: model.isSearching ? 30 : 0)
        .opacity(model.isSearching ? 1 : 0)
        .clipped()
        .allowsHitTesting(model.isSearching)
    }

    /// Whether every group name can be read in a segmented control as wide as the popup. Asked of a
    /// real control up front: the one in the popup clips both ends when it runs out of room.
    private var groupTabsFit: Bool {
        let probe = NSSegmentedControl(labels: model.groups.map(\.name), trackingMode: .selectOne,
                                       target: nil, action: nil)
        return probe.fittingSize.width <= Self.width - 20
    }

    @ViewBuilder
    private var header: some View {
        if model.groups.count > 1 {
            // Tabs while they fit; with many (or long) group names, a menu listing all of them instead.
            Group {
                if groupTabsFit {
                    Picker("", selection: $model.groupIndex) {
                        ForEach(model.groups.indices, id: \.self) { index in
                            Text(model.groups[index].name).tag(index)
                        }
                    }
                    .pickerStyle(.segmented)
                    .labelsHidden()
                } else {
                    Dropdown(selection: $model.groupIndex, options: model.groups.indices.map { index in
                        (index, model.groups[index].name.isEmpty ? " " : model.groups[index].name)
                    })
                }
            }
            .padding(10)
        } else {
            Text(model.groups.first?.name ?? "Groupa")
                .font(.headline)
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(.horizontal, 14)
                .padding(.vertical, 10)
        }
    }

    @ViewBuilder
    private var content: some View {
        if let error = model.loadError {
            Text(L("설정 불러오기 실패", "Failed to load config") + "\n" + error)
                .font(.callout)
                .foregroundStyle(.secondary)
                .multilineTextAlignment(.center)
                .frame(maxWidth: .infinity)
                .padding(20)
        } else if model.isSearching && model.rows.isEmpty {
            Text(L("일치하는 앱이 없습니다.", "No matching apps."))
                .font(.callout)
                .foregroundStyle(.secondary)
                .frame(maxWidth: .infinity)
                .padding(20)
        } else if model.rows.isEmpty {
            VStack(spacing: 10) {
                Text(L("이 그룹에 등록된 앱이 없습니다.", "No apps in this group yet."))
                    .font(.callout)
                    .foregroundStyle(.secondary)
                Button(L("앱 추가", "Add App")) { model.onOpenEditor(model.groupIndex) }
                    // Reached with ↑/↓ like the footer buttons
                    .overlay(RoundedRectangle(cornerRadius: 6)
                        .stroke(Color.accentColor, lineWidth: 2)
                        .padding(-2)
                        .opacity(model.footerSelection == .addApp ? 1 : 0))
            }
            .frame(maxWidth: .infinity)
            .padding(20)
        } else {
            let rows = model.rows
            let searching = model.isSearching
            ScrollViewReader { proxy in
                ScrollView {
                    VStack(spacing: 0) {
                        ForEach(Array(rows.enumerated()), id: \.element.id) { index, row in
                            ItemRow(
                                item: row.item,
                                index: index,
                                groupName: row.groupName,
                                // Numbers, removing and reordering belong to a group's own list
                                isSearchResult: searching,
                                isSelected: model.selection == index,
                                height: rowHeight,
                                onHover: { inside in
                                    guard Date() >= model.hoverIgnoredUntil else { return }
                                    if inside {
                                        model.selection = index
                                    } else if model.selection == index {
                                        // Mouse left the row: drop the highlight instead of leaving it behind.
                                        model.selection = nil
                                    }
                                },
                                onClick: { model.launch(index) },
                                onDelete: { model.delete(row.item.id) })
                            .id(row.id)
                            .onDrag {
                                guard !searching else { return NSItemProvider() }
                                model.draggingID = row.item.id
                                return NSItemProvider(object: row.item.id.uuidString as NSString)
                            }
                            .onDrop(of: [.text], delegate: ReorderDropDelegate(targetID: row.item.id, model: model))
                        }
                    }
                    .padding(.vertical, 5)
                }
                .frame(height: min(CGFloat(rows.count) * rowHeight + 10, maxListHeight))
                .onChange(of: model.selection) { selection in
                    let rows = model.rows
                    if let selection, rows.indices.contains(selection) {
                        proxy.scrollTo(rows[selection].id)
                    }
                }
            }
        }
    }

    private var footer: some View {
        HStack(spacing: 4) {
            Button { model.onOpenEditor(model.groupIndex) } label: {
                Label(L("그룹 설정", "Group Settings"), systemImage: "square.grid.2x2")
            }
            .buttonStyle(FooterButtonStyle(highlighted: model.footerSelection == .groupSettings))
            Button { model.onOpenPreferences() } label: {
                Label(L("환경 설정", "Preferences"), systemImage: "gearshape")
            }
            .buttonStyle(FooterButtonStyle(highlighted: model.footerSelection == .preferences))
        }
        .padding(5)
    }

    /// Shown only when a newer release is known. Opens the release page; nothing is installed from here.
    private func updateRow(_ update: UpdateChecker.Release) -> some View {
        Button { model.onOpenUpdate(update) } label: {
            Label(String(format: L("새 버전 v%@ 내려받기", "Download v%@"), update.version),
                  systemImage: "arrow.down.circle")
        }
        .buttonStyle(FooterButtonStyle(prominent: true, highlighted: model.footerSelection == .update))
        .padding(5)
        .help(L("새 버전이 있습니다. 누르면 릴리스 페이지가 열립니다.",
                "A new version is available. Click to open the release page."))
    }

    /// Shown while the hotkey could not be registered: the popup is where a dead hotkey gets noticed.
    private func hotkeyRow(_ text: String) -> some View {
        Button { model.onOpenPreferences() } label: {
            Label(text, systemImage: "exclamationmark.triangle")
                .lineLimit(1)
        }
        .buttonStyle(FooterButtonStyle(prominent: true, highlighted: model.footerSelection == .hotkey))
        .padding(5)
        .help(L("이 조합은 단축키로 쓸 수 없습니다. 누르면 환경 설정이 열립니다.",
                "This combination can't be used as a hotkey. Click to open the preferences."))
    }

    private func undoBar(_ undo: PopupModel.PendingUndo) -> some View {
        HStack(spacing: 4) {
            Text(String(format: L("'%@' 삭제됨", "Removed '%@'"), undo.item.name))
                .font(.callout)
                .lineLimit(1)
                .truncationMode(.middle)
                .padding(.leading, 9)
            Spacer(minLength: 4)
            Button(L("실행 취소", "Undo")) { model.undoDelete() }
                .buttonStyle(FooterButtonStyle(fillsWidth: false, prominent: true,
                                               highlighted: model.footerSelection == .undo))
        }
        .padding(5)
    }
}

private struct ReorderDropDelegate: DropDelegate {
    let targetID: UUID
    let model: PopupModel

    func validateDrop(info: DropInfo) -> Bool { model.draggingID != nil }

    func dropEntered(info: DropInfo) {
        withAnimation(.easeInOut(duration: 0.15)) { model.moveDragged(onto: targetID) }
    }

    func dropUpdated(info: DropInfo) -> DropProposal? { DropProposal(operation: .move) }

    func performDrop(info: DropInfo) -> Bool {
        model.endDrag()
        return true
    }
}

/// Text button that highlights on hover, like the item rows. `highlighted`: reached with ↑/↓, drawn like
/// a selected item row.
private struct FooterButtonStyle: ButtonStyle {
    var fillsWidth = true
    var prominent = false
    var highlighted = false

    func makeBody(configuration: Configuration) -> some View {
        FooterButtonBody(configuration: configuration, fillsWidth: fillsWidth, prominent: prominent,
                         highlighted: highlighted)
    }

    private struct FooterButtonBody: View {
        let configuration: Configuration
        let fillsWidth: Bool
        let prominent: Bool
        let highlighted: Bool
        @State private var isHovered = false

        private var foreground: AnyShapeStyle {
            if highlighted { return AnyShapeStyle(Color.white) }
            // Not the accent colour as text: blue on the dark popup was hard to read. The tint is in the fill.
            if prominent { return AnyShapeStyle(.primary) }
            return AnyShapeStyle(isHovered ? .primary : .secondary)
        }

        private var fill: Color {
            if highlighted { return .accentColor }
            if prominent {
                return Color.accentColor.opacity(configuration.isPressed ? 0.45 : (isHovered ? 0.35 : 0.22))
            }
            return Color.primary.opacity(configuration.isPressed ? 0.18 : (isHovered ? 0.1 : 0))
        }

        var body: some View {
            configuration.label
                .font(.callout)
                .foregroundStyle(foreground)
                .padding(.horizontal, 8)
                .padding(.vertical, 5)
                .frame(maxWidth: fillsWidth ? .infinity : nil)
                .background(RoundedRectangle(cornerRadius: 6).fill(fill))
                .contentShape(Rectangle())
                .onHover { isHovered = $0 }
        }
    }
}

private struct ItemRow: View {
    let item: LaunchItem
    let index: Int
    /// Shown for a search result from another group.
    let groupName: String?
    let isSearchResult: Bool
    let isSelected: Bool
    let height: CGFloat
    let onHover: (Bool) -> Void
    let onClick: () -> Void
    let onDelete: () -> Void

    @State private var isHovered = false

    var body: some View {
        HStack(spacing: 10) {
            Image(nsImage: item.icon)
                .resizable()
                .frame(width: 22, height: 22)
            Text(item.name)
                .lineLimit(1)
                .truncationMode(.middle)
            Spacer(minLength: 4)
            if isSearchResult {
                if let groupName {
                    Text(groupName)
                        .font(.caption)
                        .lineLimit(1)
                        .foregroundStyle(isSelected ? AnyShapeStyle(.white.opacity(0.8)) : AnyShapeStyle(.tertiary))
                        .padding(.trailing, 6)
                        .layoutPriority(-1)
                }
            } else if isHovered {
                Button(action: onDelete) {
                    Image(systemName: "xmark")
                        .font(.system(size: 10, weight: .semibold))
                        .frame(width: 20, height: 20)
                        .contentShape(Rectangle())
                }
                .buttonStyle(.plain)
                .help(L("삭제", "Remove"))
            } else if index < 9 {
                Text("\(index + 1)")
                    .font(.caption.monospacedDigit())
                    .foregroundStyle(isSelected ? AnyShapeStyle(.white.opacity(0.8)) : AnyShapeStyle(.tertiary))
                    .frame(width: 20)
            }
        }
        .foregroundStyle(isSelected ? .white : .primary)
        .opacity(item.isAvailable ? 1 : 0.45)
        .padding(.leading, 9)
        .padding(.trailing, 4)
        .frame(height: height - 2)
        .background(
            RoundedRectangle(cornerRadius: 6)
                .fill(isSelected ? Color.accentColor : .clear))
        .padding(.horizontal, 5)
        .frame(height: height)
        .contentShape(Rectangle())
        .onHover { inside in
            isHovered = inside
            onHover(inside)
        }
        .onTapGesture(perform: onClick)
    }
}

/// The text field behind the search. A real one, so that an input method (Hangul) can compose in it.
private struct SearchField: NSViewRepresentable {
    @ObservedObject var model: PopupModel

    func makeCoordinator() -> Coordinator { Coordinator(model: model) }

    func makeNSView(context: Context) -> NSTextField {
        let field = NSTextField()
        field.isBordered = false
        field.drawsBackground = false
        field.focusRingType = .none
        field.font = .systemFont(ofSize: NSFont.systemFontSize)
        field.lineBreakMode = .byTruncatingTail
        field.usesSingleLineMode = true
        field.placeholderString = L("검색", "Search")
        field.delegate = context.coordinator
        model.searchField = field
        return field
    }

    func updateNSView(_ field: NSTextField, context: Context) {
        // Cleared from outside (Esc, the clear button, the popup opening again)
        if model.query.isEmpty && !field.stringValue.isEmpty {
            (field.currentEditor() as? NSTextView)?.inputContext?.discardMarkedText()
            field.stringValue = ""
        }
    }

    final class Coordinator: NSObject, NSTextFieldDelegate {
        let model: PopupModel
        private var observer: NSObjectProtocol?

        init(model: PopupModel) {
            self.model = model
            super.init()
            // controlTextDidChange is not sent while an input method is still composing (the half-typed
            // Hangul syllable), and the list should follow that too. The text storage reports every edit.
            observer = NotificationCenter.default.addObserver(
                forName: NSTextStorage.didProcessEditingNotification, object: nil, queue: .main
            ) { [weak self] notification in
                guard let self, let field = self.model.searchField,
                      let editor = field.currentEditor() as? NSTextView,
                      notification.object as AnyObject? === editor.textStorage else { return }
                // After the edit has finished: this arrives in the middle of it
                DispatchQueue.main.async { self.sync(from: field) }
            }
        }

        deinit {
            if let observer { NotificationCenter.default.removeObserver(observer) }
        }

        func controlTextDidChange(_ notification: Notification) {
            guard let field = notification.object as? NSTextField else { return }
            sync(from: field)
        }

        private func sync(from field: NSTextField) {
            let text = field.currentEditor()?.string ?? field.stringValue
            if model.query != text { model.query = text }
        }
    }
}
