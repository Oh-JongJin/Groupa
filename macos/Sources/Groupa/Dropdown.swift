import SwiftUI

/// Selection control whose menu opens directly below the button (like a Windows combo box),
/// instead of the default pop-up that covers the button.
struct Dropdown<Value: Hashable>: View {
    @Binding var selection: Value
    let options: [(value: Value, title: String)]

    var body: some View {
        Menu {
            ForEach(options.indices, id: \.self) { index in
                let option = options[index]
                Toggle(option.title, isOn: Binding(
                    get: { option.value == selection },
                    set: { _ in selection = option.value }))
            }
        } label: {
            Text(options.first { $0.value == selection }?.title ?? "")
        }
        .frame(maxWidth: .infinity)
    }
}
