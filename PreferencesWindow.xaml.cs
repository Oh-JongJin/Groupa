using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using JumpListLauncher.Helpers;
using JumpListLauncher.Models;

namespace JumpListLauncher;

public partial class PreferencesWindow : Window
{
    private readonly Preferences _prefs;
    private string _hotkeyModifiers;
    /// <summary>The last key pressed in the hotkey box had no modifier with it and was not taken.</summary>
    /// <summary>The key just pressed in the hotkey box was not taken: the text (a Strings key) that says why.</summary>
    private string? _hotkeyRejected;
    private string _hotkeyKey;
    // What the user wants for "Start with Windows"; the checkbox itself is cleared while it is disabled
    private bool _startWithWindows;
    private bool _syncingStartWithWindows;
    // A newer release is known: the "check now" button is the update button
    private UpdateInfo? _update;
    private bool _checkingUpdate;
    // What the last "check now" found (a text name and the version it mentions), to say it again in another language
    private (string Key, string? Version)? _updateStatus;

    // The language picked in the combo box. This window, and the messages it shows, use it at once, so the
    // choice is seen before it is made; the rest of Groupa changes when it is saved.
    private string _language;

    private string T(string key) => Strings.Get(key, _language);

    /// <summary>A choice in a combo box. Its text follows the language picked in this window.</summary>
    private sealed class ComboItem : INotifyPropertyChanged
    {
        private readonly string _textKey;
        private string _display = "";

        public ComboItem(string textKey, string value)
        {
            _textKey = textKey;
            Value = value;
        }

        public string Value { get; }

        public string Display
        {
            get => _display;
            private set
            {
                if (_display == value) return;
                _display = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Display)));
            }
        }

        public void Localize(string language) => Display = Strings.Get(_textKey, language);

        public event PropertyChangedEventHandler? PropertyChanged;

        public override string ToString() => Display;
    }

    private static void Fill(System.Windows.Controls.ComboBox combo, string selected, params ComboItem[] items)
    {
        combo.DisplayMemberPath = nameof(ComboItem.Display);
        combo.ItemsSource = items;
        combo.SelectedIndex = Math.Max(0, Array.FindIndex(items, item => item.Value == selected));
    }

    public PreferencesWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => DwmHelper.ApplyTitleBarTheme(this);

        _prefs = PreferencesHelper.Load();
        _hotkeyModifiers = _prefs.HotkeyModifiers;
        _hotkeyKey = _prefs.HotkeyKey;
        _language = _prefs.Language;

        ChkUpdateCheck.IsChecked = _prefs.UpdateCheckEnabled;
        TxtVersion.Text = "Groupa v" + UpdateChecker.CurrentVersionText;

        Fill(CmbTheme, _prefs.Theme,
            new ComboItem("ThemeSystem", "system"),
            new ComboItem("ThemeDark", "dark"),
            new ComboItem("ThemeLight", "light"));

        Fill(CmbLanguage, _prefs.Language,
            new ComboItem("LangSystem", "system"),
            new ComboItem("LangKorean", "ko"),
            new ComboItem("LangEnglish", "en"));

        // Popup position (hotkey)
        Fill(CmbPopupPosition, _prefs.PopupPosition,
            new ComboItem("PopupPositionTaskbar", "taskbar"),
            new ComboItem("PopupPositionCursor", "cursor"));

        // Windows critical red (light / dark); high contrast keeps the system text color
        if (!SystemParameters.HighContrast)
        {
            TxtHotkeyError.Foreground = new System.Windows.Media.SolidColorBrush(App.IsDarkMode
                ? System.Windows.Media.Color.FromRgb(0xFF, 0x99, 0xA4)
                : System.Windows.Media.Color.FromRgb(0xC4, 0x2B, 0x1C));
        }

        // Start with Windows: also off if the user switched the entry off in Task Manager
        _startWithWindows = _prefs.StartWithWindows && Autostart.IsEnabled();

        // Hotkey
        ChkBackground.IsChecked = _prefs.RunInBackground;
        ChkHotkeyEnabled.IsChecked = _prefs.HotkeyEnabled;
        TxtHotkey.Text = HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey);
        UpdateHotkeyPanelVisibility();
        Localize();

        // Picking a language shows it here at once. Nothing is saved, and nothing outside this window
        // changes, until Save.
        CmbLanguage.SelectionChanged += (_, _) =>
        {
            if (CmbLanguage.SelectedItem is not ComboItem picked || picked.Value == _language) return;
            _language = picked.Value;
            Localize();
        };

        // Closed while the hotkey box still had the focus
        Closed += (_, _) =>
        {
            WinKeyBlocker.Stop();
            HotkeyHelper.Resume();
        };
    }

    /// <summary>Every text of this window, in the language picked in it.</summary>
    private void Localize()
    {
        Title = T("Preferences");
        LblTheme.Text = T("ThemeLabel");
        LblLanguage.Text = T("LanguageLabel");
        LblHotkey.Text = T("HotkeyLabel");
        LblPopupPosition.Text = T("PopupPositionLabel");
        BtnSave.Content = T("Save");
        BtnCancel.Content = T("Cancel");
        ChkHotkeyEnabled.Content = T("HotkeyEnabled");
        ChkBackground.Content = T("BackgroundEnabled");
        BackgroundLockInfo.ToolTip = T("BackgroundLockedHint");
        ChkStartWithWindows.Content = T("StartWithWindows");
        ChkUpdateCheck.Content = T("UpdateCheckEnabled");

        foreach (var combo in new[] { CmbTheme, CmbLanguage, CmbPopupPosition })
        {
            foreach (ComboItem item in combo.Items) item.Localize(_language);
        }

        if (TxtHotkey.IsKeyboardFocused) TxtHotkey.Text = T("HotkeyHint");
        UpdateStartWithWindows();
        UpdateHotkeyStatus();
        ShowUpdateButton();
        ShowUpdateStatus(_updateStatus?.Key, _updateStatus?.Version);
    }

    private void ChkHotkeyEnabled_Changed(object sender, RoutedEventArgs e)
    {
        UpdateHotkeyPanelVisibility();
        UpdateHotkeyStatus();
    }

    private void ChkBackground_Changed(object sender, RoutedEventArgs e)
    {
        UpdateStartWithWindows();
    }

    private void ChkStartWithWindows_Changed(object sender, RoutedEventArgs e)
    {
        if (!_syncingStartWithWindows)
            _startWithWindows = ChkStartWithWindows.IsChecked == true;
    }

    /// <summary>
    /// Starting with Windows means starting resident, so it needs background mode: without it the box
    /// is disabled and shown unchecked (the user's choice comes back when background mode does).
    /// </summary>
    private void UpdateStartWithWindows()
    {
        bool background = ChkBackground.IsChecked == true;
        _syncingStartWithWindows = true;
        ChkStartWithWindows.IsEnabled = background;
        ChkStartWithWindows.IsChecked = background && _startWithWindows;
        ChkStartWithWindows.ToolTip = background ? null : T("StartWithWindowsNeedsBackground");
        _syncingStartWithWindows = false;
    }

    /// <summary>
    /// Yellow "!" for a combination that is a risky choice, red text for one that can't be registered.
    /// </summary>
    private void UpdateHotkeyStatus()
    {
        var hotkeyText = HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey);

        var risk = HotkeyHelper.GetRisk(_hotkeyModifiers, _hotkeyKey);
        HotkeyRiskInfo.Visibility = risk == HotkeyRisk.None ? Visibility.Collapsed : Visibility.Visible;
        HotkeyRiskInfo.ToolTip = risk switch
        {
            HotkeyRisk.Typing => string.Format(T("HotkeyRiskTyping"), hotkeyText),
            HotkeyRisk.CommonShortcut => string.Format(T("HotkeyRiskCommon"), hotkeyText),
            _ => null
        };

        // A key that was just pressed in the box and not taken: say why, instead of nothing happening
        if (_hotkeyRejected is { } reason)
        {
            TxtHotkeyError.Text = T(reason);
            TxtHotkeyError.Visibility = Visibility.Visible;
            return;
        }

        bool unavailable = ChkHotkeyEnabled.IsChecked == true
            && !HotkeyHelper.IsAvailable(_hotkeyModifiers, _hotkeyKey);
        TxtHotkeyError.Text = unavailable ? T("HotkeyUnavailable") : "";
        TxtHotkeyError.Visibility = unavailable ? Visibility.Visible : Visibility.Collapsed;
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

    // While the box has the keyboard focus the user is choosing a combination. The registered hotkey is
    // given up for that time: Windows would swallow it (and open the popup) before it ever got here.
    private void TxtHotkey_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        HotkeyHelper.Suspend();
        TxtHotkey.Text = T("HotkeyHint");
        // The Win key would open the Start menu (or Cast, the Explorer…) and take the keyboard away from
        // the box. Held back for as long as the box is waiting, it only brings up the note about itself.
        WinKeyBlocker.Start(() => Dispatcher.BeginInvoke(() =>
        {
            if (TxtHotkey.IsKeyboardFocused) HotkeyKeyPressed(Key.LWin, ModifierKeys.Windows);
        }));
    }

    private void TxtHotkey_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        WinKeyBlocker.Stop();
        HotkeyHelper.Resume();
        TxtHotkey.Text = HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey);
        if (_hotkeyRejected == NeedsModifier)
        {
            // The note about the key that was not taken goes with the box's turn
            _hotkeyRejected = null;
            UpdateHotkeyStatus();
        }
        // The note about the Win key stays. Where the key could not be held back (WinKeyBlocker), it takes
        // the focus away itself (Start, or whatever Windows opens), and the note is there on coming back.
    }

    private void TxtHotkey_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key
        };
        // A Win key held back by WinKeyBlocker is down for the user, but not for the keyboard state
        var modifiers = WithWindowsKey(Keyboard.Modifiers,
            WinKeyBlocker.IsWinDown || Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin));
        if (HotkeyKeyPressed(key, modifiers)) e.Handled = true;
    }

    private const string NeedsModifier = "HotkeyNeedsModifier", NoWinKey = "HotkeyNoWinKey";

    /// <summary>
    /// The modifiers held, the Windows key among them: <see cref="Keyboard.Modifiers"/> only ever reports
    /// Ctrl, Alt and Shift, so Win+K looked like K alone.
    /// </summary>
    internal static ModifierKeys WithWindowsKey(ModifierKeys modifiers, bool windowsKeyDown) =>
        windowsKeyDown ? modifiers | ModifierKeys.Windows : modifiers;

    /// <summary>A key pressed in the hotkey box, with the modifiers held.</summary>
    /// <returns>False: the key is left to the window (Tab moves the focus on).</returns>
    internal bool HotkeyKeyPressed(Key key, ModifierKeys modifiers)
    {
        // Tab and Shift+Tab keep moving the focus (keyboard users must be able to leave the box)
        if (key == Key.Tab && (modifiers & ~ModifierKeys.Shift) == ModifierKeys.None)
            return false;

        // Esc: leave the box without changing the combination
        if (key == Key.Escape && modifiers == ModifierKeys.None)
        {
            _hotkeyRejected = null;
            BtnSave.Focus();
            UpdateHotkeyStatus();
            return true;
        }

        // The Win key is not taken. Its combinations belong to Windows (Win+K opens Cast, Win+E the
        // Explorer), which acts on them whatever this box does. Said on the key's own press: the rest
        // of such a combination may never get here.
        if (key is Key.LWin or Key.RWin || modifiers.HasFlag(ModifierKeys.Windows))
        {
            _hotkeyRejected = NoWinKey;
            UpdateHotkeyStatus();
            return true;
        }

        // Ignore modifier-only presses and keys that have no name of their own
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt
            or Key.None or Key.System or Key.ImeProcessed or Key.DeadCharProcessed)
            return true;

        // Build modifier string
        var mods = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) mods.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) mods.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) mods.Add("Shift");

        // At least one modifier: a key alone is not taken, and the line under the box says so
        if (mods.Count == 0)
        {
            _hotkeyRejected = NeedsModifier;
            UpdateHotkeyStatus();
            return true;
        }

        _hotkeyRejected = null;
        _hotkeyModifiers = string.Join("+", mods);
        _hotkeyKey = key.ToString();

        // Move focus away (ends the recording: text and our own hotkey are restored), then judge the choice
        BtnSave.Focus();
        UpdateHotkeyStatus();
        return true;
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        bool hotkeyEnabled = ChkHotkeyEnabled.IsChecked == true;
        bool background = hotkeyEnabled || ChkBackground.IsChecked == true;
        bool startWithWindows = background && _startWithWindows;

        // A new combination (or the hotkey just turned on) that can't be registered is not saved: the
        // hotkey would silently not work. An unchanged one that fails keeps showing the red text instead,
        // so other preferences can still be saved.
        bool hotkeyChanged = !_prefs.HotkeyEnabled
            || _hotkeyModifiers != _prefs.HotkeyModifiers || _hotkeyKey != _prefs.HotkeyKey;
        if (hotkeyEnabled && hotkeyChanged && !HotkeyHelper.IsAvailable(_hotkeyModifiers, _hotkeyKey))
        {
            UpdateHotkeyStatus();
            ThemedDialog.Show(
                string.Format(T("HotkeyUnavailableSave"),
                    HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey)),
                T("Preferences"), MessageBoxButton.OK, MessageBoxImage.Warning, this, _language);
            return;
        }

        // Turning background mode off: the resident instance (and its tray icon) exits.
        // Say so first, and how to open Groupa afterwards; Cancel keeps this window open, nothing saved.
        if (App.BackgroundMode && !background)
        {
            var message = T("BackgroundOffNotice");
            if (!TaskbarPin.IsPinned())
                message += "\n\n" + T("BackgroundOffNotPinned");
            if (ThemedDialog.Show(message, T("Preferences"), MessageBoxButton.OKCancel,
                    MessageBoxImage.Information, this, _language) != MessageBoxResult.OK)
                return;
        }

        // The Run entry is written here, where the user asked for it (and removed when turned off)
        if (!Autostart.Set(startWithWindows) && startWithWindows)
        {
            ThemedDialog.Show(T("StartWithWindowsFailed"), T("Preferences"),
                MessageBoxButton.OK, MessageBoxImage.Warning, this, _language);
            return;
        }

        // Only from here on: a save that was turned down above leaves the preferences as they were
        // (they are the same object the rest of the app reads)
        if (CmbTheme.SelectedItem is ComboItem theme)
            _prefs.Theme = theme.Value;
        if (CmbLanguage.SelectedItem is ComboItem lang)
            _prefs.Language = lang.Value;
        if (CmbPopupPosition.SelectedItem is ComboItem pos)
            _prefs.PopupPosition = pos.Value;
        _prefs.HotkeyEnabled = hotkeyEnabled;
        _prefs.BackgroundEnabled = background;
        _prefs.StartWithWindows = startWithWindows;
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

    // === Updates: check now / install ===

    /// <summary>"Check now", "Checking…", or, once a newer release is known, "vX.Y.Z update".</summary>
    private void ShowUpdateButton()
    {
        _update = UpdateChecker.Available;
        BtnCheckUpdate.IsEnabled = !_checkingUpdate;
        if (_checkingUpdate)
            BtnCheckUpdate.Content = T("UpdateChecking");
        else if (_update != null)
            BtnCheckUpdate.Content = string.Format(T("UpdateButton"), _update.Version.ToString(3));
        else
            BtnCheckUpdate.Content = T("UpdateCheckNow");

        // Same accent as the popup's update button
        if (_update != null && !_checkingUpdate)
            BtnCheckUpdate.SetResourceReference(ForegroundProperty, "EditorAccent");
        else
            BtnCheckUpdate.ClearValue(ForegroundProperty);
    }

    /// <param name="key">Name of the text to show under the button; null for nothing</param>
    /// <param name="version">The version the text mentions, if it does</param>
    private void ShowUpdateStatus(string? key, string? version = null)
    {
        _updateStatus = key == null ? null : (key, version);
        TxtUpdateStatus.Text = key == null ? "" : string.Format(T(key), version);
        TxtUpdateStatus.Visibility = key == null ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void BtnCheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_checkingUpdate) return;

        // A newer release is known: install it. This window stays open behind the progress window; if
        // the update is cancelled or fails the user is back here with their unsaved changes intact.
        if (_update != null)
        {
            if (Application.Current is App app && !app.StartUpdate(fromDialog: true) && IsLoaded)
                ShowUpdateButton();
            return;
        }

        // Ask GitHub now, whatever the automatic check's schedule (and even if it is turned off)
        _checkingUpdate = true;
        ShowUpdateButton();
        ShowUpdateStatus(null);

        bool ok;
        try { ok = await UpdateChecker.CheckAsync(); }
        catch { ok = false; }

        _checkingUpdate = false;
        if (!IsLoaded) return; // closed while the check was running

        ShowUpdateButton();
        if (_update != null)
            ShowUpdateStatus("UpdateFound", _update.Version.ToString(3));
        else
            ShowUpdateStatus(ok ? "UpdateUpToDate" : "UpdateCheckFailed");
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
