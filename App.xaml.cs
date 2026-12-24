using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Shell;
using JumpListLauncher.Helpers;

namespace JumpListLauncher;

public partial class App : Application
{
    public static bool IsDarkMode { get; private set; }
    /// <summary>Resident in the tray (background mode, always on with the hotkey).</summary>
    public static bool BackgroundMode { get; private set; }

    private Mutex? _mutex;
    // Indexed like InstanceSignals.All: [0]=Show, [1]=ClearCache, [2]=Settings, [3]=Preferences
    private EventWaitHandle[]? _signalEvents;
    private System.Windows.Forms.NotifyIcon? _trayIcon;
    // What clicking the tray notification that was shown last does
    private Action? _balloonClick;
    private MainWindow? _activePopup;

    /// <summary>The tray icon (background mode only), used as the popup anchor when the exe isn't pinned.</summary>
    public static System.Windows.Forms.NotifyIcon? TrayIcon => (Current as App)?._trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Restarted by an update: the instance that installed it must be gone before the single-instance
        // check below (its mutex and signal events live until it exits)
        UpdateInstaller.WaitForPreviousInstance(e.Args);

        // Load preferences
        var prefs = PreferencesHelper.Load();
        Strings.SetLanguage(prefs.Language);
        IsDarkMode = PreferencesHelper.ResolveDarkMode(prefs);
        BackgroundMode = prefs.RunInBackground;

        // A fatal error restarts the resident instance instead of leaving it gone (see CrashHandler)
        // (_signalEvents exist only in the resident instance, the one that won the single-instance mutex)
        CrashHandler.ShouldRestart = () => BackgroundMode && _signalEvents != null;
        CrashHandler.BeforeExit = () =>
        {
            _trayIcon?.Dispose(); // otherwise a dead icon stays in the tray until hovered
            _trayIcon = null;
        };

        // Started by the "Start with Windows" Run entry: go resident without opening the popup
        bool atLogin = e.Args.Length > 0 && e.Args[0] == Autostart.StartupArg;
        if (atLogin && !(BackgroundMode && prefs.StartWithWindows))
        {
            // Stale entry: the option or background mode was turned off outside the preferences window
            Autostart.Set(false);
            Shutdown();
            return;
        }

        // Started by CrashHandler after the resident instance failed: come back the same quiet way
        bool recovered = e.Args.Length > 0 && e.Args[0] == CrashHandler.RecoveredArg;
        CrashHandler.Recovered = recovered;
        if (recovered && !BackgroundMode)
        {
            Shutdown(); // background mode was turned off in the meantime: nothing to bring back
            return;
        }
        bool quietStart = atLogin || recovered;

        // Single instance check (only when hotkey mode is on)
        if (BackgroundMode)
        {
            bool isNew = TryCreateMutex();

            // After a restart the crashed instance may still be exiting (WaitForPreviousInstance gave it 5 s).
            // Giving up here would leave no Groupa at all, the very thing the restart is for: wait some more.
            for (int i = 0; recovered && !isNew && i < 20; i++)
            {
                _mutex?.Dispose();
                _mutex = null;
                Thread.Sleep(500);
                isNew = TryCreateMutex();
            }
            if (recovered && !isNew)
                CrashHandler.Log("Restart gave up: the previous Groupa is still running", null);

            if (!isNew)
            {
                // Another instance is resident: forward this command line to it (Program.Main normally
                // already did this; this covers races). Unknown arguments fall back to showing the popup.
                // At login (or after a restart) there is nothing to forward: Groupa is already resident.
                if (!quietStart && !InstanceSignals.TrySignal(e.Args))
                    InstanceSignals.TrySignal(Array.Empty<string>());
                Shutdown();
                return;
            }

            _signalEvents = CreateSignalEvents();
        }

        LoadThemeResources();
        ComboBoxWheel.Register();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        base.OnStartup(e);

        // Handle --settings / --preferences / --clear-cache arguments (no resident instance)
        if (e.Args.Length > 0)
        {
            if (e.Args[0] is "--settings" or "--preferences")
                CrashHandler.StartupCompleted = true; // the dialog is the app from here on

            if (e.Args[0] == "--settings")
            {
                new ConfigEditorWindow(AppPaths.ConfigPath).ShowDialog();
                Shutdown();
                return;
            }
            else if (e.Args[0] == "--preferences")
            {
                new PreferencesWindow().ShowDialog();
                Shutdown();
                return;
            }
            else if (e.Args[0] == "--clear-cache")
            {
                ClearCachesAndNotify();
                Shutdown();
                return;
            }
        }

        // Pre-search taskbar button
        Task.Run(WindowPositioner.RefreshTaskbarButtonCache);

        // Register the Jump List once the popup is up and at rest: it holds the UI thread for ~0.1 s, and
        // right after the first frame that would freeze the popup on its way in
        _jumpListTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _jumpListTimer.Tick += (_, _) => RegisterStartupJumpList();
        _jumpListTimer.Start();

        if (BackgroundMode)
        {
            // Setup tray icon and hotkey
            SetupTrayIcon(prefs);
            if (prefs.HotkeyEnabled)
                SetupHotkey(prefs);
            StartEventListener();
            if (prefs.StartWithWindows)
                Task.Run(Autostart.RepairPath); // the exe may have been moved since the entry was written
            if (recovered && !_hotkeyFailed) // a hotkey failure notice is the more useful one to keep
                ShowRecoveredNotice();
        }

        // Show popup on first launch; at login or after a restart just get the first popup ready
        if (quietStart)
            SchedulePrewarm();
        else
            ShowPopup(PopupTrigger.Startup);

        StartUpdateChecks();
        CrashHandler.StartupCompleted = true;
    }

    private bool TryCreateMutex()
    {
        try
        {
            _mutex = new Mutex(true, MutexName, out bool isNew);
            return isNew;
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    private void ShowRecoveredNotice()
    {
        if (_trayIcon == null) return;
        _balloonClick = () =>
        {
            // Select error.log in its folder; just open the folder if the log could not be written
            var log = AppPaths.ErrorLogPath;
            var args = File.Exists(log) ? $"/select,\"{log}\"" : $"\"{Path.GetDirectoryName(log)}\"";
            try { Process.Start("explorer.exe", args)?.Dispose(); } catch { }
        };
        _trayIcon.ShowBalloonTip(10000, "Groupa", Strings.Get("RecoveredNotice"), System.Windows.Forms.ToolTipIcon.Warning);
    }

    // === Updates ===
    // A check is started when a popup opens and it is due (about once a day); the result is cached and
    // the *next* popup shows the update button. Nothing is installed until the user clicks that button.

    private System.Windows.Threading.DispatcherTimer? _updateTimer;
    private bool _updating;
    private const string UpdateMutexName = "Groupa_Update_Mutex";

    private void StartUpdateChecks()
    {
        // Remove the previous exe after an update (off the UI thread: it may still be exiting)
        Task.Run(UpdateInstaller.CleanupLeftovers);

        // A pre-warmed popup built before the check finished doesn't have the update button yet
        UpdateChecker.AvailableChanged += () => Dispatcher.BeginInvoke(() =>
        {
            DiscardWindow(_prewarmed);
            _prewarmed = null;
            SchedulePrewarm();
        });

        // Background mode can stay up for weeks without the popup being opened
        _updateTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromHours(6) };
        _updateTimer.Tick += (_, _) => UpdateChecker.CheckIfDue(TimeSpan.Zero);
        _updateTimer.Start();
    }

    /// <summary>
    /// Non-background mode: exit now that the popup is closed, but let an update check that is in flight
    /// finish first (at most a few seconds, once a day; the process has no window meanwhile).
    /// </summary>
    public async void ShutdownWhenReady()
    {
        RegisterStartupJumpList(); // the popup was closed before the timer got to it
        try { await UpdateChecker.WaitForRunningCheckAsync(TimeSpan.FromSeconds(10)); } catch { }
        Shutdown();
    }

    private System.Windows.Threading.DispatcherTimer? _jumpListTimer;

    /// <summary>The Jump List registration of this start, if it is still to be done.</summary>
    private void RegisterStartupJumpList()
    {
        if (_jumpListTimer == null) return;
        _jumpListTimer.Stop();
        _jumpListTimer = null;
        RegisterJumpList();
    }

    /// <summary>Popup "Update" button: download the cached newer release, swap the exe and restart.</summary>
    /// <param name="fromDialog">
    /// Started from the preferences window, which is still open: if nothing was installed (cancelled or
    /// failed) the user goes back to it, so non-background mode must not exit here.
    /// </param>
    /// <returns>True if the update was installed; the app is then already shutting down to restart.</returns>
    public bool StartUpdate(bool fromDialog = false)
    {
        if (_updating) return false; // the progress window is already open (popup reopened by hotkey)

        bool installed = false;
        var info = UpdateChecker.Available;
        if (info != null)
        {
            _updating = true;
            Mutex? updateMutex = null;
            bool owned = false;
            try
            {
                // Non-background mode: another Groupa process may be installing the same update
                updateMutex = new Mutex(false, UpdateMutexName);
                try { owned = updateMutex.WaitOne(0); }
                catch (AbandonedMutexException) { owned = true; }

                if (owned)
                    installed = UpdateDialog.Run(info);
            }
            catch { }
            finally
            {
                if (owned) { try { updateMutex?.ReleaseMutex(); } catch { } }
                updateMutex?.Dispose();
                _updating = false;
            }
        }

        if (installed)
            RestartAfterUpdate();
        else if (!BackgroundMode && !fromDialog)
            Shutdown();
        return installed;
    }

    private void RestartAfterUpdate()
    {
        // Give up everything the new instance needs before starting it
        HotkeyHelper.Unregister();
        _trayIcon?.Dispose();
        _trayIcon = null;
        DisposeSignalEvents();
        if (_mutex != null)
        {
            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
            _mutex = null;
        }

        try { UpdateInstaller.StartUpdatedInstance(); } catch { }
        Shutdown();
    }

    public enum PopupTrigger { Startup, Hotkey, Signal, Tray }

    private bool _showPending;
    // Set when the popup closed because the user clicked the taskbar; see MainWindow.OwnButtonClickCheck
    private Task<bool>? _ownButtonCloseCheck;
    private DateTime _ownButtonCloseUtc;
    private DateTime _lastTaskbarCloseUtc;

    public async void ShowPopup(PopupTrigger trigger)
    {
        // If popup is already open, toggle it closed
        if (_activePopup is { IsLoaded: true } open)
        {
            if (!open.IsHiding)
            {
                open.SafeClose();
                return;
            }
            // Asked for again while it is still dropping away: that one is gone now, a new one opens
            open.SafeClose(animate: false);
            if (!BackgroundMode) return; // the process ends with its popup
        }

        // Clicking our taskbar button while the popup is open first closes it (focus loss), then the
        // relaunched exe signals "show" ~1s later. Swallow that one signal so the click acts as a toggle.
        if (trigger == PopupTrigger.Signal && _ownButtonCloseCheck is { } check)
        {
            _ownButtonCloseCheck = null;
            if ((DateTime.UtcNow - _ownButtonCloseUtc).TotalSeconds < 3)
            {
                bool own = false;
                try { own = await check; } catch { }
                if (own) return;
            }
        }

        // Same for the tray icon: mouse-down closes the popup, then MouseClick fires on mouse-up.
        if (trigger == PopupTrigger.Tray && (DateTime.UtcNow - _lastTaskbarCloseUtc).TotalMilliseconds < 500)
            return;

        // Ignore repeated triggers while the taskbar button lookup is in flight
        if (_showPending) return;
        _showPending = true;
        try
        {
            await WindowPositioner.UpdateCursorPositionAsync(byClick: trigger != PopupTrigger.Hotkey);
        }
        catch { }
        finally
        {
            _showPending = false;
        }

        var mainWindow = TakePrewarmedOrNewWindow();
        _activePopup = mainWindow;
        mainWindow.Closed += (s, e) =>
        {
            _activePopup = null;
            SchedulePrewarm();
            if (mainWindow.DeactivatedOnTaskbar)
                _lastTaskbarCloseUtc = DateTime.UtcNow;
            if (mainWindow.OwnButtonClickCheck is { } ownCheck)
            {
                _ownButtonCloseCheck = ownCheck;
                _ownButtonCloseUtc = DateTime.UtcNow;
            }
        };
        mainWindow.ShowPopupWindow();

        // After the popup is up. Background mode: delayed, so it doesn't compete with icon loading.
        // Otherwise start right away: the process only lives until the popup closes (ShutdownWhenReady).
        UpdateChecker.CheckIfDue(BackgroundMode ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(300));
    }

    // === Pre-warmed popup (background mode only) ===
    // Building MainWindow (XAML parse, config load, icon cache lookups) is the bulk of the show latency,
    // so after a popup closes we build the next one while idle and just Show() it on the next trigger.
    private MainWindow? _prewarmed;
    private (DateTime Config, DateTime Prefs) _prewarmedStamp;

    private static (DateTime Config, DateTime Prefs) GetSettingsStamp()
    {
        try
        {
            return (File.GetLastWriteTimeUtc(AppPaths.ConfigPath), File.GetLastWriteTimeUtc(AppPaths.PreferencesPath));
        }
        catch
        {
            return (DateTime.MinValue, DateTime.MinValue);
        }
    }

    private void SchedulePrewarm()
    {
        if (!BackgroundMode || _prewarmed != null) return;

        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, (Action)(() =>
        {
            if (!BackgroundMode || _prewarmed != null || _activePopup != null) return;
            try
            {
                // Take the stamp first: if the ctor itself writes a default config, the window is discarded later
                var stamp = GetSettingsStamp();
                var window = new MainWindow(prewarm: true);
                if (!window.LoadFailed)
                    window.PrepareHandle();
                TaskbarPin.IsPinned(); // resolve the pins now, while idle (cached until they change)
                _prewarmedStamp = stamp;
                _prewarmed = window;
            }
            catch
            {
                _prewarmed = null;
            }
        }));
    }

    private MainWindow TakePrewarmedOrNewWindow()
    {
        var window = _prewarmed;
        _prewarmed = null;

        // Discard if config/preferences changed since it was built (editor, reorder, language/theme…),
        // or if loading failed (a fresh window shows the error to the user).
        if (window != null && !window.LoadFailed && GetSettingsStamp() == _prewarmedStamp)
            return window;

        DiscardWindow(window);
        return new MainWindow();
    }

    // A constructed Window is registered in Application.Windows; closing it (even never shown) unregisters it.
    private static void DiscardWindow(MainWindow? window)
    {
        if (window == null) return;
        try { window.Close(); } catch { }
    }

    private static bool _highContrastApplied;

    private void LoadThemeResources()
    {
        var themeUri = IsDarkMode
            ? new Uri("Themes/DarkTheme.xaml", UriKind.Relative)
            : new Uri("Themes/LightTheme.xaml", UriKind.Relative);
        var theme = new ResourceDictionary { Source = themeUri };

        // Windows high contrast: replace every theme color with the user's system colors. Done on the
        // dictionary before it is used, so the styles inside it (StaticResource) pick up these values.
        _highContrastApplied = SystemParameters.HighContrast;
        if (_highContrastApplied)
            ApplyHighContrastColors(theme);

        Resources.MergedDictionaries.Clear();
        Resources.MergedDictionaries.Add(theme);
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("Themes/Controls.xaml", UriKind.Relative) });
    }

    private static void ApplyHighContrastColors(ResourceDictionary d)
    {
        static System.Windows.Media.Color Alpha(System.Windows.Media.Color c, byte a) =>
            System.Windows.Media.Color.FromArgb(a, c.R, c.G, c.B);
        void Brush(string key, System.Windows.Media.Color c)
        {
            var b = new System.Windows.Media.SolidColorBrush(c);
            b.Freeze();
            d[key] = b;
        }

        var window = System.Windows.SystemColors.WindowColor;
        var text = System.Windows.SystemColors.WindowTextColor;
        var highlight = System.Windows.SystemColors.HighlightColor;
        var highlightText = System.Windows.SystemColors.HighlightTextColor;
        var gray = System.Windows.SystemColors.GrayTextColor;
        var face = System.Windows.SystemColors.ControlColor;
        var hover = Alpha(highlight, 0x55);
        var pressed = Alpha(highlight, 0x80);

        // Popup
        Brush("PopupBackground", window);
        Brush("PopupBorder", text);
        Brush("HeaderForeground", text);
        Brush("ItemForeground", text);
        Brush("ItemHoverBackground", hover);
        Brush("ItemFocusBackground", pressed);
        Brush("SeparatorBrush", gray);
        Brush("FooterItemForeground", text);
        Brush("ItemHintForeground", text); // GrayText is meant for disabled controls
        Brush("TabSelectedBackground", hover);
        Brush("TabSelectedBorder", highlight);
        Brush("TabSelectedForeground", text);
        d["HoverColor"] = hover;
        d["TransparentColor"] = Alpha(window, 0);

        // Settings windows
        Brush("EditorWindowBg", window);
        Brush("EditorButtonBg", face);
        Brush("EditorButtonHover", hover);
        Brush("EditorButtonPressed", pressed);
        Brush("EditorInputBg", window);
        Brush("EditorBorderColor", text);
        Brush("EditorSelectedBg", pressed);
        Brush("EditorSecondaryText", gray);
        Brush("EditorAccent", highlight);
        Brush("EditorAccentForeground", highlightText);
    }

    /// <summary>
    /// Apply saved preferences to the running process: theme, language and hotkey/background mode.
    /// New windows pick these up; the pre-warmed popup is rebuilt, tray menu and jump list are relabeled.
    /// </summary>
    public void ApplyPreferences()
    {
        var prefs = PreferencesHelper.Load();

        bool englishNames = Strings.EnglishChosen;
        Strings.SetLanguage(prefs.Language);
        if (Strings.EnglishChosen != englishNames)
            IconExtractor.ClearDisplayNames();

        var dark = PreferencesHelper.ResolveDarkMode(prefs);
        if (dark != IsDarkMode)
        {
            IsDarkMode = dark;
            LoadThemeResources();
        }

        // The pre-warmed popup was built with the old theme/strings
        DiscardWindow(_prewarmed);
        _prewarmed = null;

        if (_trayIcon != null)
            _trayIcon.ContextMenuStrip = BuildTrayMenu();
        RegisterJumpList();

        ReloadHotkey();
        SchedulePrewarm();
        UpdateChecker.CheckIfDue(TimeSpan.FromSeconds(1)); // "check for updates" may just have been turned on
    }

    /// <summary>
    /// Windows light/dark or high contrast switch while running (matters in background mode, where the
    /// process stays up). Light/dark only counts when the theme preference is "system".
    /// </summary>
    private void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        // The light/dark switch arrives as WM_SETTINGCHANGE "ImmersiveColorSet" → General
        if (e.Category is not (Microsoft.Win32.UserPreferenceCategory.General
            or Microsoft.Win32.UserPreferenceCategory.Color
            or Microsoft.Win32.UserPreferenceCategory.VisualStyle
            or Microsoft.Win32.UserPreferenceCategory.Accessibility)) return;
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var prefs = PreferencesHelper.Load();
                var dark = PreferencesHelper.ResolveDarkMode(prefs); // fixed dark/light ignores Windows
                bool highContrast = SystemParameters.HighContrast;
                // Color category: high contrast colors themselves may have changed
                bool colorsChanged = highContrast && e.Category == Microsoft.Win32.UserPreferenceCategory.Color;
                if (dark == IsDarkMode && highContrast == _highContrastApplied && !colorsChanged) return;

                IsDarkMode = dark;
                LoadThemeResources();
                DiscardWindow(_prewarmed);
                _prewarmed = null;
                SchedulePrewarm();
            }
            catch { }
        });
    }

    // The hotkey is enabled but could not be registered (taken by another program, or an unknown key name)
    private bool _hotkeyFailed;
    private System.Windows.Threading.DispatcherTimer? _hotkeyRetryTimer;

    private void SetupHotkey(Models.Preferences prefs)
    {
        bool ok = RegisterHotkey(prefs);
        if (_trayIcon == null) return;

        // Three places say so, since a notification is easy to miss (or hidden by Do Not Disturb):
        // the notification itself (clicking it opens the preferences), the tray icon's tooltip, and
        // the preferences window, which shows the problem next to the hotkey.
        if (!ok)
        {
            var hotkeyText = HotkeyHelper.FormatHotkey(prefs.HotkeyModifiers, prefs.HotkeyKey);
            _balloonClick = () => { _activePopup?.SafeClose(animate: false); OpenPreferencesDialog(); };
            _trayIcon.ShowBalloonTip(10000, "Groupa",
                string.Format(Strings.Get("HotkeyFailedNotice"), hotkeyText),
                System.Windows.Forms.ToolTipIcon.Warning);
        }
    }

    private bool RegisterHotkey(Models.Preferences prefs)
    {
        bool ok = HotkeyHelper.Register(prefs.HotkeyModifiers, prefs.HotkeyKey, () => Dispatcher.BeginInvoke(() => ShowPopup(PopupTrigger.Hotkey)));
        _hotkeyFailed = !ok;
        if (_trayIcon != null)
            _trayIcon.Text = TrayTip(prefs);

        // Whoever holds the combination may let go of it later (that program exits): keep trying
        // quietly, so the hotkey comes back by itself instead of staying dead until a restart.
        if (ok)
        {
            _hotkeyRetryTimer?.Stop();
        }
        else
        {
            if (_hotkeyRetryTimer == null)
            {
                _hotkeyRetryTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
                _hotkeyRetryTimer.Tick += (_, _) =>
                {
                    var current = PreferencesHelper.Load();
                    if (_hotkeyFailed && BackgroundMode && current.HotkeyEnabled)
                        RegisterHotkey(current);
                    else
                        _hotkeyRetryTimer?.Stop();
                };
            }
            _hotkeyRetryTimer.Start();
        }
        return ok;
    }

    private const string MutexName = "Groupa_SingleInstance_Mutex";

    private static EventWaitHandle[]? CreateSignalEvents()
    {
        var events = new List<EventWaitHandle>();
        foreach (var name in InstanceSignals.All)
        {
            try
            {
                events.Add(new EventWaitHandle(false, EventResetMode.AutoReset, name));
            }
            catch
            {
                try { events.Add(EventWaitHandle.OpenExisting(name)); }
                catch { foreach (var ev in events) ev.Dispose(); return null; }
            }
        }
        return events.ToArray();
    }

    private void DisposeSignalEvents()
    {
        if (_signalEvents == null) return;
        foreach (var ev in _signalEvents) ev.Dispose();
        _signalEvents = null;
    }

    /// <summary>
    /// Listens for requests forwarded by relaunched instances (taskbar click, jump-list commands).
    /// </summary>
    private void StartEventListener()
    {
        var events = _signalEvents;
        if (events == null) return;

        Task.Run(() =>
        {
            while (true)
            {
                int index;
                try { index = WaitHandle.WaitAny(events); }
                catch { break; } // disposed: background mode turned off / exiting

                Action? action = index switch
                {
                    0 => () => ShowPopup(PopupTrigger.Signal),
                    1 => () => { _activePopup?.SafeClose(animate: false); ClearCachesAndNotify(); },
                    2 => () => { _activePopup?.SafeClose(animate: false); OpenSettingsDialog(); },
                    3 => () => { _activePopup?.SafeClose(animate: false); OpenPreferencesDialog(); },
                    _ => null
                };
                if (action != null)
                    Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Send, action);
            }
        });
    }

    // === Dialogs (shared by popup buttons, tray menu and forwarded jump-list commands) ===

    /// <summary>Brings an already open settings/preferences dialog to the front instead of stacking another.</summary>
    private bool ActivateOpenDialog()
    {
        foreach (Window w in Windows)
        {
            if ((w is ConfigEditorWindow || w is PreferencesWindow) && w.IsVisible)
            {
                if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                w.Activate();
                return true;
            }
        }
        return false;
    }

    public void OpenSettingsDialog(int groupIndex = 0)
    {
        if (ActivateOpenDialog()) return;

        new ConfigEditorWindow(AppPaths.ConfigPath, groupIndex).ShowDialog();

        if (!BackgroundMode)
            Shutdown();
    }

    public void OpenPreferencesDialog()
    {
        if (ActivateOpenDialog()) return;

        new PreferencesWindow().ShowDialog(); // applies on save via ApplyPreferences

        if (!BackgroundMode)
            Shutdown();
    }

    /// <summary>Jump list "Clear Cache": wipe icon/name caches (incl. the pre-warmed popup) and re-register.</summary>
    private void ClearCachesAndNotify()
    {
        ClearJumpListCache();
        IconExtractor.ClearCache();
        DiscardWindow(_prewarmed);
        _prewarmed = null;
        RegisterJumpList();

        ThemedDialog.Show(
            Strings.IsKorean ? "캐시가 초기화되었습니다." : "Cache cleared.",
            "Groupa", MessageBoxButton.OK, MessageBoxImage.Information);

        SchedulePrewarm();
    }

    /// <summary>
    /// Dynamically apply hotkey preference changes without restart.
    /// </summary>
    public void ReloadHotkey()
    {
        var prefs = PreferencesHelper.Load();
        BackgroundMode = prefs.RunInBackground;

        // Unregister existing hotkey
        HotkeyHelper.Unregister();
        _hotkeyFailed = false;
        _hotkeyRetryTimer?.Stop();

        if (BackgroundMode)
        {
            if (_trayIcon == null)
            {
                SetupTrayIcon(prefs);
            }
            else
            {
                _trayIcon.Text = TrayTip(prefs);
            }

            if (prefs.HotkeyEnabled)
                SetupHotkey(prefs);

            // Setup single instance mutex if not exists
            if (_mutex == null)
            {
                try
                {
                    _mutex = new Mutex(true, MutexName, out _);
                    _signalEvents = CreateSignalEvents();
                    StartEventListener();
                }
                catch { }
            }
        }
        else
        {
            DiscardWindow(_prewarmed);
            _prewarmed = null;

            // Disable: remove tray icon
            _trayIcon?.Dispose();
            _trayIcon = null;
            DisposeSignalEvents();
            if (_mutex != null)
            {
                try { _mutex.ReleaseMutex(); } catch { }
                _mutex.Dispose();
                _mutex = null;
            }

            // If no window is visible, shut down cleanly
            if (_activePopup == null || !_activePopup.IsLoaded)
            {
                Shutdown();
            }
        }
    }

    private void SetupTrayIcon(Models.Preferences prefs)
    {
        _trayIcon = new System.Windows.Forms.NotifyIcon();

        try
        {
            var exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (exePath != null)
                _trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
        }
        catch
        {
            _trayIcon.Icon = SystemIcons.Application;
        }

        _trayIcon.Text = TrayTip(prefs);
        _trayIcon.Visible = true;

        _trayIcon.MouseClick += (s, e) =>
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left)
                Dispatcher.BeginInvoke(() => ShowPopup(PopupTrigger.Tray));
        };

        // Notifications: "hotkey could not be registered" (opens the preferences, where it is fixed) and
        // "restarted after an error" (opens the folder with error.log)
        _trayIcon.BalloonTipClicked += (s, e) =>
        {
            if (_balloonClick is { } action)
                Dispatcher.BeginInvoke(action);
        };

        _trayIcon.ContextMenuStrip = BuildTrayMenu();
    }

    private string TrayTip(Models.Preferences prefs)
    {
        if (!prefs.HotkeyEnabled) return "Groupa";
        var hotkeyText = HotkeyHelper.FormatHotkey(prefs.HotkeyModifiers, prefs.HotkeyKey);
        var tip = _hotkeyFailed
            ? "Groupa - " + string.Format(Strings.Get("HotkeyFailedTrayTip"), hotkeyText)
            : $"Groupa ({hotkeyText})";
        return tip.Length > 63 ? tip.Substring(0, 63) : tip;
    }

    private System.Windows.Forms.ContextMenuStrip BuildTrayMenu()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add(Strings.Get("EditorTitle"), null, (s, e) =>
        {
            Dispatcher.BeginInvoke(() => { _activePopup?.SafeClose(animate: false); OpenSettingsDialog(); });
        });
        menu.Items.Add(Strings.Get("Preferences"), null, (s, e) =>
        {
            Dispatcher.BeginInvoke(() => { _activePopup?.SafeClose(animate: false); OpenPreferencesDialog(); });
        });
        menu.Items.Add("-");
        menu.Items.Add(Strings.Get("Close"), null, (s, e) =>
        {
            Dispatcher.BeginInvoke(() => ExitApp());
        });

        return menu;
    }

    /// <summary>
    /// Non-background mode: the popup closed because our own taskbar button was clicked. That click
    /// relaunches the exe ~1s later, which would open a fresh popup. Briefly own the show event so the
    /// relaunched instance just signals it and exits (Program.Main), then shut down.
    /// </summary>
    public async void ShutdownSwallowingRelaunch(Task<bool> ownButtonCheck)
    {
        bool own = false;
        try { own = await ownButtonCheck; } catch { }

        if (own)
        {
            try
            {
                using var evt = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceSignals.Show);
                await Task.Run(() => evt.WaitOne(3000));
            }
            catch { }
        }

        ShutdownWhenReady();
    }

    private void ExitApp()
    {
        HotkeyHelper.Unregister();
        _trayIcon?.Dispose();
        DisposeSignalEvents();
        if (_mutex != null)
        {
            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
        }
        Shutdown();
    }

    private void RegisterJumpList()
    {
        var exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
        var jumpList = new JumpList();
        jumpList.ShowRecentCategory = false;
        jumpList.ShowFrequentCategory = false;

        jumpList.JumpItems.Add(new JumpTask
        {
            Title = Strings.IsKorean ? "캐시 초기화" : "Clear Cache",
            Description = Strings.IsKorean ? "우클릭 메뉴 캐시 초기화" : "Clear right-click menu cache",
            ApplicationPath = exePath,
            Arguments = "--clear-cache",
            IconResourcePath = Path.Combine(Environment.SystemDirectory, "shell32.dll"),
            IconResourceIndex = 238,
            CustomCategory = ""
        });

        JumpList.SetJumpList(this, jumpList);
        try
        {
            jumpList.Apply();
        }
        catch { }
    }

    private void ClearJumpListCache()
    {
        try
        {
            // Clear WPF JumpList
            var jumpList = new JumpList();
            jumpList.ShowRecentCategory = false;
            jumpList.ShowFrequentCategory = false;
            JumpList.SetJumpList(this, jumpList);
            jumpList.Apply();
        }
        catch { }

        // NOTE: Never delete files under %APPDATA%\Microsoft\Windows\Recent\{Automatic,Custom}Destinations.
        // Those folders hold EVERY app's jump list, including File Explorer's Quick Access pins
        // (f01b4d95cf55d32a.automaticDestinations-ms). Re-applying our own JumpList above is enough
        // to reset Groupa's entries.
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        HotkeyHelper.Unregister();
        _trayIcon?.Dispose();
        DisposeSignalEvents();
        if (_mutex != null)
        {
            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
        }
        base.OnExit(e);
    }
}
