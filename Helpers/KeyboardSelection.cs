using System.Windows;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Marks the popup button that ↑/↓ highlighted. The button styles draw it the way they used to draw the
/// keyboard focus, which now stays in the search box (see <see cref="PopupSelection"/>).
/// </summary>
public static class KeyboardSelection
{
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.RegisterAttached("IsSelected", typeof(bool), typeof(KeyboardSelection),
            new FrameworkPropertyMetadata(false));

    public static bool GetIsSelected(DependencyObject d) => (bool)d.GetValue(IsSelectedProperty);
    public static void SetIsSelected(DependencyObject d, bool value) => d.SetValue(IsSelectedProperty, value);
}
