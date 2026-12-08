using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ComboBox = System.Windows.Controls.ComboBox;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Mouse wheel over a closed combo box changes its selection, without having to click/focus it first
/// (WPF only does that for a focused combo box). Registered once for every ComboBox in the app.
/// </summary>
public static class ComboBoxWheel
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered) return;
        _registered = true;
        EventManager.RegisterClassHandler(typeof(ComboBox), UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(OnPreviewMouseWheel));
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Open drop-down: let its list scroll normally
        if (sender is not ComboBox combo || combo.IsDropDownOpen || combo.Items.Count == 0) return;
        var next = combo.SelectedIndex + (e.Delta > 0 ? -1 : 1);
        combo.SelectedIndex = Math.Clamp(next, 0, combo.Items.Count - 1);
        e.Handled = true;
    }
}
