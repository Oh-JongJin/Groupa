using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using JumpListLauncher.Helpers;
using JumpListLauncher.Models;

namespace JumpListLauncher;

public partial class PreferencesWindow : Window
{
    private readonly Preferences _prefs;
    private string _hotkeyModifiers;
    private string _hotkeyKey;

    private record ComboItem(string Display, string Value)
    {
        public override string ToString() => Display;
    }

    public PreferencesWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => DwmHelper.ApplyTitleBarTheme(this);

        _prefs = PreferencesHelper.Load();
        _hotkeyModifiers = _prefs.HotkeyModifiers;
        _hotkeyKey = _prefs.HotkeyKey;

        // Localize labels
        Title = Strings.Get("Preferences");
        LblTheme.Text = Strings.Get("ThemeLabel");
        LblLanguage.Text = Strings.Get("LanguageLabel");
        LblHotkey.Text = Strings.Get("HotkeyLabel");
        LblPopupPosition.Text = Strings.Get("PopupPositionLabel");
        BtnSave.Content = Strings.Get("Save");
        BtnCancel.Content = Strings.Get("Cancel");
        ChkHotkeyEnabled.Content = Strings.Get("HotkeyEnabled");
        ChkBackground.Content = Strings.Get("BackgroundEnabled");
        BackgroundLockInfo.ToolTip = Strings.Get("BackgroundLockedHint");
        ChkUpdateCheck.Content = Strings.Get("UpdateCheckEnabled");
        ChkUpdateCheck.IsChecked = _prefs.UpdateCheckEnabled;
        TxtVersion.Text = "Groupa v" + UpdateChecker.CurrentVersionText;

        // Theme ComboBox
        var themeItems = new[]
        {
            new ComboItem(Strings.Get("ThemeSystem"), "system"),
            new ComboItem(Strings.Get("ThemeDark"), "dark"),
            new ComboItem(Strings.Get("ThemeLight"), "light"),
        };
        CmbTheme.ItemsSource = themeItems;
        CmbTheme.SelectedIndex = _prefs.Theme switch
        {
            "dark" => 1,
            "light" => 2,
            _ => 0
        };

        // Language ComboBox
        var langItems = new[]
        {
            new ComboItem(Strings.Get("LangSystem"), "system"),
            new ComboItem(Strings.Get("LangKorean"), "ko"),
            new ComboItem(Strings.Get("LangEnglish"), "en"),
        };
        CmbLanguage.ItemsSource = langItems;
        CmbLanguage.SelectedIndex = _prefs.Language switch
        {
            "ko" => 1,
            "en" => 2,
            _ => 0
        };

        // Popup position (hotkey)
        CmbPopupPosition.ItemsSource = new[]
        {
            new ComboItem(Strings.Get("PopupPositionTaskbar"), "taskbar"),
            new ComboItem(Strings.Get("PopupPositionCursor"), "cursor"),
        };
        CmbPopupPosition.SelectedIndex = _prefs.PopupPosition == "cursor" ? 1 : 0;

        // Hotkey
        ChkBackground.IsChecked = _prefs.RunInBackground;
        ChkHotkeyEnabled.IsChecked = _prefs.HotkeyEnabled;
        TxtHotkey.Text = HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey);
        UpdateHotkeyPanelVisibility();
    }

    private void ChkHotkeyEnabled_Changed(object sender, RoutedEventArgs e)
    {
        UpdateHotkeyPanelVisibility();
    }

    private void UpdateHotkeyPanelVisibility()
    {
        bool hotkey = ChkHotkeyEnabled.IsChecked == true;
        HotkeyPanel.Visibility = hotkey ? Visibility.Visible : Visibility.Collapsed;

        // The hotkey needs the resident instance: background mode stays checked and can't be changed.
        // Turning the hotkey back off unlocks it, still checked.
        if (hotkey) ChkBackground.IsChecked = true;
        ChkBackground.IsEnabled = !hotkey;
        BackgroundLockInfo.Visibility = hotkey ? Visibility.Visible : Visibility.Collapsed;
    }

    private void TxtHotkey_GotFocus(object sender, RoutedEventArgs e)
    {
        TxtHotkey.Text = Strings.Get("HotkeyHint");
    }

    private void TxtHotkey_LostFocus(object sender, RoutedEventArgs e)
    {
        TxtHotkey.Text = HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey);
    }

    private void TxtHotkey_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        // Ignore modifier-only presses
        if (key == Key.LeftCtrl || key == Key.RightCtrl ||
            key == Key.LeftShift || key == Key.RightShift ||
            key == Key.LeftAlt || key == Key.RightAlt ||
            key == Key.LWin || key == Key.RWin)
            return;

        // Build modifier string
        var mods = new List<string>();
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) mods.Add("Ctrl");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) mods.Add("Alt");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) mods.Add("Shift");

        if (mods.Count == 0) return; // Require at least one modifier

        _hotkeyModifiers = string.Join("+", mods);
        _hotkeyKey = key.ToString();
        TxtHotkey.Text = HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey);

        // Move focus away
        BtnSave.Focus();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (CmbTheme.SelectedItem is ComboItem theme)
            _prefs.Theme = theme.Value;
        if (CmbLanguage.SelectedItem is ComboItem lang)
            _prefs.Language = lang.Value;

        if (CmbPopupPosition.SelectedItem is ComboItem pos)
            _prefs.PopupPosition = pos.Value;

        bool hotkeyEnabled = ChkHotkeyEnabled.IsChecked == true;
        bool background = hotkeyEnabled || ChkBackground.IsChecked == true;

        // Turning background mode off: the resident instance (and its tray icon) exits.
        // Say so first, and how to open Groupa afterwards; Cancel keeps this window open, nothing saved.
        if (App.BackgroundMode && !background)
        {
            var message = Strings.Get("BackgroundOffNotice");
            if (!TaskbarPin.IsPinned())
                message += "\n\n" + Strings.Get("BackgroundOffNotPinned");
            if (ThemedDialog.Show(message, Strings.Get("Preferences"), MessageBoxButton.OKCancel,
                    MessageBoxImage.Information, this) != MessageBoxResult.OK)
                return;
        }

        _prefs.HotkeyEnabled = hotkeyEnabled;
        _prefs.BackgroundEnabled = background;
        _prefs.HotkeyModifiers = _hotkeyModifiers;
        _prefs.HotkeyKey = _hotkeyKey;
        _prefs.UpdateCheckEnabled = ChkUpdateCheck.IsChecked == true;

        PreferencesHelper.Save(_prefs);

        if (Application.Current is App app)
        {
            app.ApplyPreferences();
        }

        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }
}
