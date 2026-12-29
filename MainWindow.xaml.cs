using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using JumpListLauncher.Models;
using JumpListLauncher.Helpers;

namespace JumpListLauncher;

public class AppDisplayItem : INotifyPropertyChanged
{
    private string _name = "";
    public string Name
    {
        get => _name;
        set { _name = value; OnPropertyChanged(); }
    }
    public string Path { get; set; } = "";
    public bool HasCustomName { get; set; }

    private BitmapSource? _icon;
    public BitmapSource? Icon
    {
        get => _icon;
        set { _icon = value; OnPropertyChanged(); }
    }

    private string _numberHint = "";
    /// <summary>"1".."9" for the first nine items (the number keys launch them), else empty.</summary>
    public string NumberHint
    {
        get => _numberHint;
        set { if (_numberHint != value) { _numberHint = value; OnPropertyChanged(); } }
    }

    private bool _isSelected;
    /// <summary>Highlighted from the keyboard (↑/↓, or the first search result).</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } }
    }

    /// <summary>The item's group, for an item of another group than the one on screen (shown in search results).</summary>
    public string GroupLabel { get; init; } = "";
    public bool HasGroupLabel => GroupLabel.Length > 0;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class GroupTabItem : INotifyPropertyChanged
{
    public string GroupName { get; set; } = "";
    public int Index { get; set; }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public partial class MainWindow : Window
{
    private readonly string _configPath;
    private ObservableCollection<AppDisplayItem>? _displayItems;
    private AppConfig? _config;
    private int _selectedGroupIndex;
    private List<GroupTabItem>? _groupTabs;
    private bool _initialHeightLocked;
    private bool _isClosing;

    private readonly bool _suppressLoadErrors;

    /// <summary>True if the config failed to load (only tracked for pre-warmed windows).</summary>
    public bool LoadFailed { get; private set; }

    public MainWindow() : this(prewarm: false) { }

    /// <param name="prewarm">
    /// Built ahead of time while idle (background mode) so the next show is instant.
    /// Load errors are not shown here; the caller discards the window and builds a fresh one on show.
    /// </param>
    public MainWindow(bool prewarm)
    {
        _suppressLoadErrors = prewarm;
        InitializeComponent();
        HoverHelper.Attach(this);
        _configPath = AppPaths.ConfigPath;

        // Apply localized strings
        TxtSettings.Text = Strings.Get("Settings");

        LoadConfigFast();

        TxtPreferences.Text = Strings.Get("Preferences");
        BtnEmptyAdd.Content = Strings.Get("AddApp");
        BtnUndo.Content = Strings.Get("Undo");
        BtnSearchClear.ToolTip = Strings.Get("SearchClear");
        System.Windows.Automation.AutomationProperties.SetName(BtnSearchClear, Strings.Get("SearchClear"));
        System.Windows.Automation.AutomationProperties.SetName(SearchBox, Strings.Get("Search"));

        // Update button: from the cached result of the last check (no network here)
        if (PreferencesHelper.Load().UpdateCheckEnabled && UpdateChecker.Available is { } update)
        {
            TxtUpdate.Text = string.Format(Strings.Get("UpdateButton"), update.Version.ToString(3));
            BtnUpdate.ToolTip = Strings.Get("UpdateButtonTip");
            UpdateSeparator.Visibility = Visibility.Visible;
            BtnUpdate.Visibility = Visibility.Visible;
        }

        Loaded += MainWindow_Loaded;
        // After the first frame, not before: the first time a text box gets the focus in a process, the
        // text input services (input methods) start up, which takes ~100 ms. The popup must not wait for it.
        // With the motion on, that start-up would freeze it half way: there the focus comes once the popup
        // is at rest (EndMotion). A key pressed before that takes the focus there itself (OnPreviewKeyDown).
        ContentRendered += (_, _) =>
        {
            StartShowMotion();
            if (_motion != Motion.Showing || _textInputStarted) FocusSearchBox();
        };
        Deactivated += MainWindow_Deactivated;
        Closing += (s, e) =>
        {
            _isClosing = true;
            Deactivated -= MainWindow_Deactivated;
        };
        Closed += (_, _) =>
        {
            _motion = Motion.None;
            StopFrames();
            OutsideDragWatcher.Stop(this);
        };
        SizeChanged += MainWindow_SizeChanged;
    }

    // Fixed anchor: the bottom edge Y position of the popup (never changes)
    private double _bottomAnchorY;
    private double _iconCenterX;
    private bool _anchored;

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_anchored)
        {
            // Keep bottom fixed, grow upward
            double top = _bottomAnchorY - ActualHeight;
            double left = _iconCenterX - (ActualWidth / 2.0);

            // Clamp left to current monitor work area
            var workArea = WindowPositioner.GetCurrentMonitorWorkArea();
            var src = PresentationSource.FromVisual(this);
            double dpiX = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            double workLeft = workArea.Left / dpiX;
            double workWidth = workArea.Width / dpiX;
            if (left < workLeft + 8) left = workLeft + 8;
            if (left + ActualWidth > workLeft + workWidth - 8)
                left = workLeft + workWidth - ActualWidth - 8;

            PlaceAt(left, top);
        }
    }

    private void LoadConfigFast()
    {
        try
        {
            if (!File.Exists(_configPath))
            {
                var defaultConfig = new AppConfig();
                defaultConfig.Groups.Add(new AppGroup
                {
                    GroupName = "Groupa",
                    Apps = new[]
                    {
                        "C:\\Windows\\System32\\notepad.exe",
                        "calc.exe",
                        "C:\\Windows\\explorer.exe"
                    }.Select(p => new AppEntry { Name = "", Path = p }).ToList()
                });
                SaveConfig(defaultConfig);
            }

            var configJson = File.ReadAllText(_configPath);
            _config = JsonSerializer.Deserialize<AppConfig>(configJson);

            if (_config != null)
            {
                _config.MigrateIfNeeded();

                // Build group tabs
                _groupTabs = new List<GroupTabItem>();
                for (int i = 0; i < _config.Groups.Count; i++)
                {
                    _groupTabs.Add(new GroupTabItem
                    {
                        GroupName = _config.Groups[i].GroupName,
                        Index = i,
                        IsSelected = i == 0
                    });
                }

                // Show tab bar only when multiple groups, hide header text to avoid duplication
                bool multiGroup = _config.Groups.Count > 1;
                GroupTabs.Visibility = multiGroup ? Visibility.Visible : Visibility.Collapsed;
                HeaderText.Visibility = multiGroup ? Visibility.Collapsed : Visibility.Visible;
                GroupTabs.ItemsSource = _groupTabs;

                _selectedGroupIndex = 0;
                LoadGroup(0);
            }
        }
        catch (Exception ex)
        {
            LoadFailed = true;
            if (_suppressLoadErrors) return;
            ThemedDialog.Show($"{Strings.Get("ErrorLoad")}: {ex.Message}", Strings.Get("Error"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadGroup(int index)
    {
        if (_config == null || index < 0 || index >= _config.Groups.Count) return;

        _selectedGroupIndex = index;
        var group = _config.Groups[index];
        HeaderText.Text = group.GroupName;

        _displayItems = new ObservableCollection<AppDisplayItem>();
        foreach (var app in group.Apps)
            _displayItems.Add(CreateDisplayItem(app));

        // Keep the 1-9 hints, the highlight and the search in step with removals, undo and reordering
        _displayItems.CollectionChanged += (_, _) =>
        {
            UpdateNumberHints();
            _searchIndex = null;
            KeepSelectionOnItem(_highlightedItem);
        };
        UpdateNumberHints();
        _searchIndex = null;

        _selection.Clear(); // a row number means nothing in another list
        HideUndo(); // an undo only applies to the group it was made in

        // Update tab selection
        if (_groupTabs != null)
        {
            foreach (var tab in _groupTabs)
                tab.IsSelected = tab.Index == index;
        }

        if (IsSearching)
        {
            // The search stays: it lists every group anyway, this one's matches first from now on
            UpdateSearch(selectFirst: true);
        }
        else
        {
            AppList.ItemsSource = _displayItems;
            UpdateEmptyState();
            ApplySelection();
        }
    }

    /// <summary>A row for the list, with whatever name and icon are known right now (see <see cref="LoadDetailsInBackground"/>).</summary>
    private static AppDisplayItem CreateDisplayItem(AppEntry app, string groupLabel = "")
    {
        bool hasCustom = !string.IsNullOrWhiteSpace(app.Name);
        var cachedName = hasCustom ? app.Name : IconExtractor.GetCachedDisplayName(app.Path);
        var fastName = !string.IsNullOrEmpty(cachedName)
            ? cachedName
            : (hasCustom ? app.Name : (System.IO.Path.GetFileNameWithoutExtension(app.Path) is { Length: > 0 } fn ? fn : app.Path));

        return new AppDisplayItem
        {
            Name = fastName,
            Path = app.Path,
            HasCustomName = hasCustom,
            Icon = IconExtractor.GetCachedIcon(app.Path),
            GroupLabel = groupLabel,
        };
    }

    private void GroupTab_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element && element.DataContext is GroupTabItem tab)
        {
            LoadGroup(tab.Index);
            StartBackgroundDetailsLoading();
        }
    }

    private void StartBackgroundDetailsLoading()
    {
        if (_displayItems == null) return;
        LoadDetailsInBackground(_displayItems.ToList());
    }

    private void LoadDetailsInBackground(List<AppDisplayItem> itemsSnapshot)
    {
        if (itemsSnapshot.Count == 0) return;
        Task.Run(() =>
        {
            foreach (var item in itemsSnapshot)
            {
                try
                {
                    // Resolve localized display name in background (0ms UI thread impact)
                    if (!item.HasCustomName)
                    {
                        var realName = IconExtractor.GetDisplayName(item.Path);
                        if (!string.IsNullOrWhiteSpace(realName) && realName != item.Name)
                        {
                            Dispatcher.BeginInvoke(() =>
                            {
                                item.Name = realName;
                                RefreshSearchSoon(); // the search goes by the name on screen
                            });
                        }
                    }

                    var bmp = IconExtractor.ExtractIcon(item.Path);
                    bmp?.Freeze();
                    Dispatcher.BeginInvoke(() => item.Icon = bmp);
                }
                catch { }
            }
        });
    }

    private void SaveConfig(AppConfig config)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        File.WriteAllText(_configPath, JsonSerializer.Serialize(config, options));
    }

    private bool _handlePrepared;

    /// <summary>
    /// Create the HWND and apply the backdrop without showing the window, so background mode can do it
    /// ahead of time while idle. Layout can't be done here (WPF skips layout for hidden windows), so
    /// sizing/positioning still happens in Loaded, inside Show(). Idempotent.
    /// </summary>
    public void PrepareHandle()
    {
        if (_handlePrepared) return;
        _handlePrepared = true;

        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        _hwnd = hwnd;
        System.Windows.Interop.HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        DwmHelper.EnableMica(this);
    }

    private const int WM_SYSCOMMAND = 0x0112;
    private const int SC_MINIMIZE = 0xF020;

    /// <summary>
    /// The popup is shown in the taskbar (so the pinned button gets the "running" underline). Clicking
    /// the taskbar button of the active window then asks it to minimize instead of relaunching the exe,
    /// so treat that as the toggle-close. (ResizeMode=CanMinimize is required for the taskbar to send it.)
    /// </summary>
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (WindowOpacity.KeepLayered(msg, wParam, lParam, _layered))
        {
            handled = true;
            return IntPtr.Zero;
        }
        if (msg == WM_SYSCOMMAND && (wParam.ToInt64() & 0xFFF0) == SC_MINIMIZE)
        {
            handled = true;
            // No relaunch/signal follows this click, so the deactivation must not arm the signal swallow
            _closingByTaskbarToggle = true;
            Dispatcher.BeginInvoke(() => SafeClose());
        }
        return IntPtr.Zero;
    }

    public void ShowPopupWindow()
    {
        // Only pinned: the button then merges into the pin (running underline, click-to-toggle).
        // Unpinned, it would be a temporary button that appears and disappears with the popup.
        // Not in background mode: each click starts a new process and is normally from the pin, and
        // checking the pins (~80 ms of shortcut resolving) would add to every launch.
        ShowInTaskbar = !App.BackgroundMode || TaskbarPin.IsPinned();
        PrepareHandle();
        PrepareShowMotion();
        Show();
        Activate();

        // Dragging a taskbar button (ours included) takes the focus from nobody, so nothing would close
        // the popup: it would stay over the place the button was dragged away from
        OutsideDragWatcher.Start(this, () => Dispatcher.BeginInvoke(() => SafeClose()));
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        PrepareHandle();
        UpdateLayout();

        var (left, top) = WindowPositioner.CalculatePosition(this);
        _towardsTaskbar = WindowPositioner.TowardsTaskbar;
        PlaceAt(left, top);

        // Lock the height to the first group's rendered size, then switch to Width-only auto sizing
        if (!_initialHeightLocked)
        {
            Height = ActualHeight;
            SizeToContent = SizeToContent.Width;
            _initialHeightLocked = true;
        }

        // Store the fixed bottom anchor = top + height (this never changes)
        _bottomAnchorY = top + ActualHeight;
        _iconCenterX = left + (ActualWidth / 2.0);
        _anchored = true;

        // No Activate() here: with a pre-created handle, Loaded fires in the middle of Show() where
        // Activate() throws. ShowPopupWindow() activates right after Show() returns.

        // Load details and icons asynchronously in background
        StartBackgroundDetailsLoading();
    }

    /// <summary>True if the popup closed because the user clicked somewhere on the taskbar/tray.</summary>
    public bool DeactivatedOnTaskbar { get; private set; }

    /// <summary>
    /// Set when the popup lost focus to a taskbar click: resolves to true if that click was on our own
    /// taskbar button. That click relaunches the exe and signals "show" ~1s later, which must be swallowed
    /// so the click acts as a toggle instead of close-then-reopen.
    /// </summary>
    public Task<bool>? OwnButtonClickCheck { get; private set; }

    /// <param name="animate">
    /// False where something else opens right after (a dialog, the popup again): no closing motion, and
    /// one already on screen is cut short.
    /// </param>
    public void SafeClose(bool animate = true)
    {
        if (_isClosing)
        {
            if (!animate && IsHiding) EndMotion();
            return;
        }
        _isClosing = true;

        Deactivated -= MainWindow_Deactivated;

        // The popup drops away first; FinishClose follows when it is gone
        if (animate && StartHideMotion()) return;
        FinishClose();
    }

    private void FinishClose()
    {
        _motion = Motion.None;
        StopFrames();

        try
        {
            Close();
        }
        catch { }

        if (!App.BackgroundMode)
        {
            if (OwnButtonClickCheck != null && Application.Current is App app)
                app.ShutdownSwallowingRelaunch(OwnButtonClickCheck);
            else if (Application.Current is App current)
                current.ShutdownWhenReady();
            else
                Application.Current.Shutdown();
        }
    }

    private bool _closingByTaskbarToggle;

    private void MainWindow_Deactivated(object? sender, EventArgs e)
    {

        if (!_closingByTaskbarToggle && WindowPositioner.IsCursorOverTaskbar())
        {
            DeactivatedOnTaskbar = true;
            OwnButtonClickCheck = WindowPositioner.IsCursorOnOwnTaskbarButtonAsync();
        }
        SafeClose();
    }

    private void AppItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.DataContext is AppDisplayItem item)
            LaunchItem(item);
    }

    private void LaunchItem(AppDisplayItem item)
    {
        try
        {
            Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true });
            SafeClose();
        }
        catch (Exception ex)
        {
            ThemedDialog.Show($"{Strings.Get("ErrorLaunch")}: {ex.Message}", Strings.Get("Error"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Close the popup (without the deactivation side effects) before opening a dialog.</summary>
    private void CloseForDialog()
    {
        Deactivated -= MainWindow_Deactivated;
        _isClosing = true;
        try { Close(); } catch { }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        CloseForDialog();
        (Application.Current as App)?.OpenSettingsDialog(_selectedGroupIndex);
    }

    private void Preferences_Click(object sender, RoutedEventArgs e)
    {
        CloseForDialog();
        (Application.Current as App)?.OpenPreferencesDialog();
    }

    private void Update_Click(object sender, RoutedEventArgs e)
    {
        CloseForDialog();
        (Application.Current as App)?.StartUpdate();
    }

    // === Empty group ===

    private void UpdateEmptyState()
    {
        // An empty group offers to add an app; a search without matches only says so
        bool searching = IsSearching;
        EmptyState.Visibility = ShownItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = Strings.Get(searching ? "SearchNoMatch" : "EmptyGroup");
        BtnEmptyAdd.Visibility = searching ? Visibility.Collapsed : Visibility.Visible;
    }

    private void EmptyAdd_Click(object sender, RoutedEventArgs e)
    {
        // Open the editor on the group being viewed so apps can be added right away
        CloseForDialog();
        (Application.Current as App)?.OpenSettingsDialog(_selectedGroupIndex);
    }

    // === Quick delete (✕) with undo ===

    private sealed record PendingUndo(AppDisplayItem Item, AppEntry Entry, int Index, int GroupIndex);

    private PendingUndo? _pendingUndo;
    private System.Windows.Threading.DispatcherTimer? _undoTimer;

    private void DeleteItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.DataContext is AppDisplayItem item)
            DeleteItem(item);
    }

    private void DeleteItem(AppDisplayItem item)
    {
        if (_displayItems == null || _config == null) return;
        if (IsSearching) return; // removing belongs to a group's own list (the ✕ is hidden in results)
        if (_selectedGroupIndex < 0 || _selectedGroupIndex >= _config.Groups.Count) return;

        try
        {
            int index = _displayItems.IndexOf(item);
            if (index < 0) return;

            // Keep the original entry (custom name etc.) so undo restores it exactly
            var group = _config.Groups[_selectedGroupIndex];
            var entry = group.Apps.FirstOrDefault(a => a.Path == item.Path)
                        ?? new AppEntry { Name = "", Path = item.Path };

            _displayItems.Remove(item);
            SaveConfigOrder();
            RelockFirstGroupHeight();
            UpdateEmptyState();

            ShowUndo(new PendingUndo(item, entry, index, _selectedGroupIndex));
        }
        catch { }
    }

    private void ShowUndo(PendingUndo undo)
    {
        _pendingUndo = undo;
        UndoText.Text = string.Format(Strings.Get("ItemRemoved"), undo.Item.Name);
        UndoBar.Visibility = Visibility.Visible;

        _undoTimer ??= new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        _undoTimer.Tick -= UndoTimer_Tick;
        _undoTimer.Tick += UndoTimer_Tick;
        _undoTimer.Stop();
        _undoTimer.Start();
    }

    private void UndoTimer_Tick(object? sender, EventArgs e) => HideUndo();

    private void HideUndo()
    {
        _undoTimer?.Stop();
        _pendingUndo = null;
        UndoBar.Visibility = Visibility.Collapsed;
        if (_selection.Footer == FooterStop.Undo) // the bar is gone
        {
            _selection.Clear();
            ApplySelection();
        }
    }

    private void Undo_Click(object sender, RoutedEventArgs e) => UndoDelete();

    private void UndoDelete()
    {
        var undo = _pendingUndo;
        HideUndo();
        if (undo == null || _displayItems == null || _config == null) return;
        ClearSearch(); // back to the group's own list, where the item returns
        if (undo.GroupIndex != _selectedGroupIndex || undo.GroupIndex >= _config.Groups.Count) return;

        try
        {
            var group = _config.Groups[undo.GroupIndex];
            group.Apps.Insert(Math.Min(undo.Index, group.Apps.Count), undo.Entry);
            _displayItems.Insert(Math.Min(undo.Index, _displayItems.Count), undo.Item);
            SaveConfig(_config);
            RelockFirstGroupHeight();
            UpdateEmptyState();
        }
        catch { }
    }

    /// <summary>The popup height is locked to the first group's content; re-measure it after it changes.</summary>
    private void RelockFirstGroupHeight()
    {
        if (_selectedGroupIndex != 0 || !_initialHeightLocked) return;

        SizeToContent = SizeToContent.WidthAndHeight;
        UpdateLayout();
        Height = ActualHeight;
        SizeToContent = SizeToContent.Width;
    }

    // === Keyboard ===
    // Typing searches (see "Search" below). ↑/↓ move the highlight between apps and the buttons below them,
    // Enter launches (or presses the highlighted button), 1–9 launch directly while nothing is typed,
    // ←/→ or Ctrl+(Shift+)Tab switch groups (←/→ on the footer: between its buttons; with text typed: the
    // caret), Ctrl+Z undoes a quick delete, Esc clears the search and then closes.

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled) return;

        if (_isClosing)
        {
            // On its way out: a key must not start an app from a popup that is as good as gone
            e.Handled = true;
            return;
        }

        var mods = Keyboard.Modifiers;
        var key = e.Key;

        if (mods == ModifierKeys.Control && key == Key.Z)
        {
            UndoDelete();
            e.Handled = true;
            return;
        }

        if (key == Key.Tab)
        {
            // Ctrl+(Shift+)Tab switches groups. Plain Tab does nothing: the focus stays in the search box
            if (mods.HasFlag(ModifierKeys.Control))
                SwitchGroup(mods.HasFlag(ModifierKeys.Shift) ? -1 : +1);
            e.Handled = true;
            return;
        }

        // Whatever is not a shortcut below is typing, and goes to the search box
        FocusSearchBox();
        if (mods != ModifierKeys.None) return;

        bool searching = IsSearching;
        switch (key)
        {
            case Key.Down:
            case Key.Up:
                if (_selection.Move(key == Key.Down ? +1 : -1, ShownItems.Count, FooterRows()))
                    ApplySelection();
                e.Handled = true;
                return;
            case Key.Left:
            case Key.Right:
                // With text typed ←/→ move the caret in it, unless a footer button is highlighted
                if (searching && _selection.Footer == null) return;
                // On the footer row ←/→ only move between its two buttons (nothing past either end);
                // everywhere else they switch groups
                int delta = key == Key.Left ? -1 : +1;
                if (_selection.MoveWithinFooterRow(delta))
                    ApplySelection();
                else
                    SwitchGroup(delta);
                e.Handled = true;
                return;
            case Key.Enter:
                ActivateSelection();
                e.Handled = true;
                return;
            case Key.Escape:
                // Esc first gives the full list back, then closes (OnKeyDown)
                if (SearchBox.Text.Length > 0)
                {
                    ClearSearch();
                    e.Handled = true;
                }
                return;
            case Key.Space:
                // A search does not start with a space: nothing on screen would show that one was typed
                if (!searching) e.Handled = true;
                return;
        }

        // 1-9 open an app directly; once something is typed, digits are part of the search
        if (searching) return;
        int number = key switch
        {
            >= Key.D1 and <= Key.D9 => key - Key.D1,
            >= Key.NumPad1 and <= Key.NumPad9 => key - Key.NumPad1,
            _ => -1
        };
        if (number >= 0 && _displayItems != null && number < _displayItems.Count)
        {
            LaunchItem(_displayItems[number]);
            e.Handled = true;
        }
    }

    /// <summary>Number the first nine items, matching the 1-9 keys (see OnPreviewKeyDown).</summary>
    private void UpdateNumberHints()
    {
        if (_displayItems == null) return;
        for (int i = 0; i < _displayItems.Count; i++)
            _displayItems[i].NumberHint = i < 9 ? (i + 1).ToString() : "";
    }

    // === Highlight ===
    // What ↑/↓ selected. The keyboard focus is not used for this: it stays in the search box.

    private readonly PopupSelection _selection = new();
    private AppDisplayItem? _highlightedItem;
    private Button? _highlightedButton;

    /// <summary>The rows on screen: the group's apps, or the results while searching.</summary>
    private IList<AppDisplayItem> ShownItems =>
        _searchResults ?? (IList<AppDisplayItem>?)_displayItems ?? Array.Empty<AppDisplayItem>();

    private List<FooterStop[]> FooterRows() => PopupSelection.FooterRows(
        addApp: BtnEmptyAdd.IsVisible, undo: UndoBar.IsVisible, update: BtnUpdate.IsVisible);

    private Button? ButtonFor(FooterStop? stop) => stop switch
    {
        FooterStop.AddApp => BtnEmptyAdd,
        FooterStop.Undo => BtnUndo,
        FooterStop.GroupSettings => BtnSettings,
        FooterStop.Preferences => BtnPreferences,
        FooterStop.Update => BtnUpdate,
        _ => null,
    };

    /// <summary>Show <see cref="_selection"/> on screen (after dropping one that is no longer there).</summary>
    private void ApplySelection(bool scrollIntoView = true)
    {
        var items = ShownItems;
        if (_selection.Item is int stale && (stale < 0 || stale >= items.Count))
            _selection.Clear();
        if (_selection.Footer is FooterStop stop && !FooterRows().Any(row => row.Contains(stop)))
            _selection.Clear();

        var item = _selection.Item is int index ? items[index] : null;
        if (!ReferenceEquals(item, _highlightedItem))
        {
            if (_highlightedItem != null) _highlightedItem.IsSelected = false;
            _highlightedItem = item;
            if (item != null) item.IsSelected = true;
        }

        var button = ButtonFor(_selection.Footer);
        if (!ReferenceEquals(button, _highlightedButton))
        {
            if (_highlightedButton != null) KeyboardSelection.SetIsSelected(_highlightedButton, false);
            _highlightedButton = button;
            if (button != null) KeyboardSelection.SetIsSelected(button, true);
        }

        if (item != null && scrollIntoView) AppList.ScrollIntoView(item);
    }

    /// <summary>After the rows changed (removed, restored, reordered): the highlight stays on the same app.</summary>
    private void KeepSelectionOnItem(AppDisplayItem? item)
    {
        if (_selection.Item == null) return;
        int index = item != null ? ShownItems.IndexOf(item) : -1;
        if (index >= 0) _selection.SelectItem(index);
        else _selection.Clear();
        ApplySelection(scrollIntoView: false);
    }

    /// <summary>Enter: launch the highlighted app, or press the highlighted button.</summary>
    private void ActivateSelection()
    {
        var items = ShownItems;
        if (_selection.Item is int index && index >= 0 && index < items.Count)
        {
            LaunchItem(items[index]);
            return;
        }
        ButtonFor(_selection.Footer)?.RaiseEvent(
            new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
    }

    private void SwitchGroup(int delta)
    {
        if (_config == null || _config.Groups.Count <= 1) return;

        int count = _config.Groups.Count;
        LoadGroup((_selectedGroupIndex + delta + count) % count);
        StartBackgroundDetailsLoading();

        // Keep keyboard flow going: highlight the first app of the new group. (While searching the first
        // result is highlighted already.)
        if (!IsSearching && ShownItems.Count > 0)
        {
            _selection.SelectItem(0);
            ApplySelection();
        }
    }

    // === Search ===
    // Whatever is typed while the popup is open goes to SearchBox. Not empty: the list shows the matches
    // from every group (PopupSearch), the first one highlighted and ready for Enter.

    private const double SearchRowHeight = 30;
    /// <summary>Room for about six results, also in a popup whose own list is shorter than that.</summary>
    private const double MinSearchListHeight = 240;

    /// <summary>The rows on screen while searching; null otherwise.</summary>
    private List<AppDisplayItem>? _searchResults;
    /// <summary>Every group's rows, to search in. The current group's are the ones already on screen.</summary>
    private List<List<AppDisplayItem>>? _searchIndex;
    private double _heightBeforeSearch;
    private bool _searchRefreshQueued;

    private bool IsSearching => _searchResults != null;

    /// <summary>A text box had the focus in this process before: the text input services are running.</summary>
    private static bool _textInputStarted;

    private void FocusSearchBox()
    {
        if (_isClosing) return;
        if (!SearchBox.IsKeyboardFocused) SearchBox.Focus();
        _textInputStarted = true;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateSearch(selectFirst: true);

    private void SearchClear_Click(object sender, RoutedEventArgs e)
    {
        ClearSearch();
        FocusSearchBox();
    }

    private void ClearSearch()
    {
        if (SearchBox.Text.Length > 0)
        {
            // A syllable still being composed by an input method is not text yet, and clearing the box
            // under it can leave it behind. Taking the focus away first makes the input method finish.
            bool focused = SearchBox.IsKeyboardFocused;
            if (focused) Keyboard.ClearFocus();
            SearchBox.Clear();
            if (focused) SearchBox.Focus();
        }
        UpdateSearch(selectFirst: true);
    }

    private List<List<AppDisplayItem>> SearchIndex()
    {
        if (_searchIndex != null) return _searchIndex;

        var index = new List<List<AppDisplayItem>>();
        var created = new List<AppDisplayItem>();
        if (_config != null)
        {
            for (int g = 0; g < _config.Groups.Count; g++)
            {
                if (g == _selectedGroupIndex && _displayItems != null)
                {
                    index.Add(_displayItems.ToList());
                    continue;
                }
                var group = _config.Groups[g];
                var items = group.Apps.Select(app => CreateDisplayItem(app, group.GroupName)).ToList();
                index.Add(items);
                created.AddRange(items);
            }
        }
        _searchIndex = index;
        LoadDetailsInBackground(created);
        return index;
    }

    /// <param name="selectFirst">
    /// The text changed: highlight the best match. False when only the rows may have changed (a name was
    /// resolved in the background): the highlight stays where it is.
    /// </param>
    private void UpdateSearch(bool selectFirst)
    {
        if (_isClosing) return;

        var query = SearchBox.Text;
        if (!PopupSearch.IsSearching(query))
        {
            if (IsSearching) LeaveSearch();
            return;
        }

        var keep = selectFirst ? null : _highlightedItem;
        bool wasItemSelected = _selection.Item != null;
        bool entering = !IsSearching;

        var results = PopupSearch.Find(SearchIndex(), _selectedGroupIndex, query, item => item.Name, item => item.Path);
        if (entering) EnterSearch();
        _searchResults = results;
        AppList.ItemsSource = results;
        UpdateEmptyState();

        if (selectFirst || wasItemSelected)
        {
            int index = keep != null ? results.IndexOf(keep) : -1;
            if (index < 0 && results.Count > 0) index = 0;
            if (index >= 0) _selection.SelectItem(index);
            else _selection.Clear();
        }
        ApplySelection();

        // Rows moved under a resting mouse pointer: only the highlighted row should look selected
        HoverHelper.SetSuppress(this, true);
    }

    /// <summary>
    /// The row for the text takes its room from the list. A short popup grows instead (upwards: its bottom
    /// edge stays put), so that a handful of results fit. The width stays as it is: the results change
    /// with every key, and the popup should not.
    /// </summary>
    private void EnterSearch()
    {
        _heightBeforeSearch = ActualHeight;
        AppList.MaxHeight = Math.Max(AppList.ActualHeight - SearchRowHeight, MinSearchListHeight);
        SearchRow.Height = SearchRowHeight;
        AppList.Tag = "search"; // the row template hides the number and ✕, and shows the group name

        if (_initialHeightLocked)
        {
            Width = ActualWidth;
            MinHeight = _heightBeforeSearch;
            SizeToContent = SizeToContent.Height;
        }
    }

    private void LeaveSearch()
    {
        _searchResults = null;
        SearchRow.Height = 0;
        AppList.Tag = null;
        AppList.ClearValue(MaxHeightProperty);
        AppList.ItemsSource = _displayItems;

        if (_initialHeightLocked)
        {
            SizeToContent = SizeToContent.Manual;
            ClearValue(MinHeightProperty);
            Height = _heightBeforeSearch;
            SizeToContent = SizeToContent.Width;
        }

        UpdateEmptyState();
        _selection.Clear();
        ApplySelection();
    }

    /// <summary>A name on screen changed (resolved in the background): the results may differ now.</summary>
    private void RefreshSearchSoon()
    {
        if (!IsSearching || _searchRefreshQueued) return;
        _searchRefreshQueued = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, () =>
        {
            _searchRefreshQueued = false;
            if (IsSearching) UpdateSearch(selectFirst: false);
        });
    }

    // === Drag & Drop Reorder ===
    private Point _dragStartPoint;
    private AppDisplayItem? _draggedItem;

    private void AppList_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);

        // Find the clicked AppDisplayItem
        if (e.OriginalSource is DependencyObject source)
        {
            var listBoxItem = FindAncestor<ListBoxItem>(source);
            if (listBoxItem != null)
                _draggedItem = listBoxItem.DataContext as AppDisplayItem;
        }
    }

    private void AppList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggedItem == null)
            return;
        if (IsSearching) return; // reordering belongs to a group's own list

        var pos = e.GetPosition(null);
        var diff = _dragStartPoint - pos;

        // Only start drag if moved enough (avoid accidental drags)
        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            // Check if we're over the delete button — don't start drag
            if (e.OriginalSource is DependencyObject src)
            {
                var button = FindAncestor<Button>(src);
                if (button != null && button.Content?.ToString() == "✕")
                    return;
            }

            var data = new DataObject("AppDisplayItem", _draggedItem);
            DragDrop.DoDragDrop(AppList, data, DragDropEffects.Move);
            _draggedItem = null;
        }
    }

    private void AppList_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("AppDisplayItem") || _displayItems == null)
            return;

        e.Effects = DragDropEffects.Move;
        e.Handled = true;

        var pos = e.GetPosition(AppList);
        int insertIndex = GetInsertionIndex(pos);

        // Position the indicator line
        if (insertIndex >= 0)
        {
            double y = GetInsertionY(insertIndex);
            DropIndicator.Margin = new Thickness(12, y, 12, 0);
            DropIndicator.Visibility = Visibility.Visible;
        }
    }

    private void AppList_DragLeave(object sender, DragEventArgs e)
    {
        DropIndicator.Visibility = Visibility.Collapsed;
    }

    private void AppList_Drop(object sender, DragEventArgs e)
    {
        DropIndicator.Visibility = Visibility.Collapsed;

        if (!e.Data.GetDataPresent("AppDisplayItem") || _displayItems == null)
            return;

        var droppedItem = e.Data.GetData("AppDisplayItem") as AppDisplayItem;
        if (droppedItem == null) return;

        var pos = e.GetPosition(AppList);
        int newIndex = GetInsertionIndex(pos);
        int oldIndex = _displayItems.IndexOf(droppedItem);

        if (oldIndex < 0 || newIndex < 0) return;

        // Adjust index if moving downward
        if (newIndex > oldIndex) newIndex--;
        if (newIndex == oldIndex) return;

        _displayItems.Move(oldIndex, newIndex);
        SaveConfigOrder();
    }

    private int GetInsertionIndex(Point position)
    {
        if (_displayItems == null || _displayItems.Count == 0) return 0;

        for (int i = 0; i < _displayItems.Count; i++)
        {
            var container = AppList.ItemContainerGenerator.ContainerFromIndex(i) as ListBoxItem;
            if (container == null) continue;

            var topLeft = container.TranslatePoint(new Point(0, 0), AppList);
            double midY = topLeft.Y + container.ActualHeight / 2.0;

            if (position.Y < midY)
                return i;
        }
        return _displayItems.Count;
    }

    private double GetInsertionY(int index)
    {
        if (_displayItems == null || _displayItems.Count == 0) return 0;

        if (index < _displayItems.Count)
        {
            var container = AppList.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
            if (container != null)
            {
                var topLeft = container.TranslatePoint(new Point(0, 0), AppList);
                return topLeft.Y;
            }
        }

        // After last item
        var lastContainer = AppList.ItemContainerGenerator.ContainerFromIndex(_displayItems.Count - 1) as ListBoxItem;
        if (lastContainer != null)
        {
            var topLeft = lastContainer.TranslatePoint(new Point(0, 0), AppList);
            return topLeft.Y + lastContainer.ActualHeight;
        }
        return 0;
    }

    private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T found) return found;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private void SaveConfigOrder()
    {
        if (_displayItems == null || _config == null) return;
        if (_selectedGroupIndex < 0 || _selectedGroupIndex >= _config.Groups.Count) return;
        try
        {
            var group = _config.Groups[_selectedGroupIndex];

            // Rebuild apps list from current display order
            var newApps = new List<AppEntry>();
            foreach (var displayItem in _displayItems)
            {
                var original = group.Apps.FirstOrDefault(a => a.Path == displayItem.Path);
                newApps.Add(original ?? new AppEntry { Name = "", Path = displayItem.Path });
            }
            group.Apps = newApps;

            SaveConfig(_config);
        }
        catch { }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            SafeClose();
        }
    }
}