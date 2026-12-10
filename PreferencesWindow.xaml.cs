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
    // What the user wants for "Start with Windows"; the checkbox itself is cleared while it is disabled
    private bool _startWithWindows;
    private bool _syncingStartWithWindows;
    // A newer release is known: the "check now" button is the update button
    private UpdateInfo? _update;
    private bool _checkingUpdate;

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
        ChkStartWithWindows.Content = Strings.Get("StartWithWindows");
        ChkUpdateCheck.Content = Strings.Get("UpdateCheckEnabled");
        ChkUpdateCheck.IsChecked = _prefs.UpdateCheckEnabled;
        TxtVersion.Text = "Groupa v" + UpdateChecker.CurrentVersionText;
        ShowUpdateButton();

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
        UpdateStartWithWindows();
        UpdateHotkeyStatus();

        // Closed while the hotkey box still had the focus
        Closed += (_, _) => HotkeyHelper.Resume();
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
        ChkStartWithWindows.ToolTip = background ? null : Strings.Get("StartWithWindowsNeedsBackground");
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
            HotkeyRisk.Typing => string.Format(Strings.Get("HotkeyRiskTyping"), hotkeyText),
            HotkeyRisk.CommonShortcut => string.Format(Strings.Get("HotkeyRiskCommon"), hotkeyText),
            _ => null
        };

        bool unavailable = ChkHotkeyEnabled.IsChecked == true
            && !HotkeyHelper.IsAvailable(_hotkeyModifiers, _hotkeyKey);
        TxtHotkeyError.Text = unavailable ? Strings.Get("HotkeyUnavailable") : "";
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
        TxtHotkey.Text = Strings.Get("HotkeyHint");
    }

    private void TxtHotkey_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        HotkeyHelper.Resume();
        TxtHotkey.Text = HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey);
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
        var modifiers = Keyboard.Modifiers;

        // Tab and Shift+Tab keep moving the focus (keyboard users must be able to leave the box)
        if (key == Key.Tab && (modifiers & ~ModifierKeys.Shift) == ModifierKeys.None)
            return;

        e.Handled = true;

        // Esc: leave the box without changing the combination
        if (key == Key.Escape && modifiers == ModifierKeys.None)
        {
            BtnSave.Focus();
            return;
        }

        // Ignore modifier-only presses and keys that have no name of their own
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin
            or Key.None or Key.System or Key.ImeProcessed or Key.DeadCharProcessed)
            return;

        // Build modifier string
        var mods = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) mods.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) mods.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) mods.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) mods.Add("Win");

        if (mods.Count == 0) return; // Require at least one modifier

        _hotkeyModifiers = string.Join("+", mods);
        _hotkeyKey = key.ToString();

        // Move focus away (ends the recording: text and our own hotkey are restored), then judge the choice
        BtnSave.Focus();
        UpdateHotkeyStatus();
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
                string.Format(Strings.Get("HotkeyUnavailableSave"),
                    HotkeyHelper.FormatHotkey(_hotkeyModifiers, _hotkeyKey)),
                Strings.Get("Preferences"), MessageBoxButton.OK, MessageBoxImage.Warning, this);
            return;
        }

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

        // The Run entry is written here, where the user asked for it (and removed when turned off)
        if (!Autostart.Set(startWithWindows) && startWithWindows)
        {
            ThemedDialog.Show(Strings.Get("StartWithWindowsFailed"), Strings.Get("Preferences"),
                MessageBoxButton.OK, MessageBoxImage.Warning, this);
            return;
        }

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
            BtnCheckUpdate.Content = Strings.Get("UpdateChecking");
        else if (_update != null)
            BtnCheckUpdate.Content = string.Format(Strings.Get("UpdateButton"), _update.Version.ToString(3));
        else
            BtnCheckUpdate.Content = Strings.Get("UpdateCheckNow");

        // Same accent as the popup's update button
        if (_update != null && !_checkingUpdate)
            BtnCheckUpdate.SetResourceReference(ForegroundProperty, "EditorAccent");
        else
            BtnCheckUpdate.ClearValue(ForegroundProperty);
    }

    private void ShowUpdateStatus(string? text)
    {
        TxtUpdateStatus.Text = text ?? "";
        TxtUpdateStatus.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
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
            ShowUpdateStatus(string.Format(Strings.Get("UpdateFound"), _update.Version.ToString(3)));
        else
            ShowUpdateStatus(Strings.Get(ok ? "UpdateUpToDate" : "UpdateCheckFailed"));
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
