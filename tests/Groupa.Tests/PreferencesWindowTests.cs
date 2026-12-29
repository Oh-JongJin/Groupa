using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using JumpListLauncher;
using JumpListLauncher.Helpers;
using JumpListLauncher.Models;

namespace Groupa.Tests;

/// <summary>
/// The Preferences window shows the language picked in it at once, and changes nothing outside itself
/// until it is saved. The window is built but never shown. (Saving is not tried here: it writes the
/// Windows startup entry.)
/// </summary>
[Collection(SharedStateCollection.Name)]
public class PreferencesWindowTests : TempDataTestBase
{
    // One thread for every window of these tests, with the app's resources (the window's styles) on it
    private static readonly Lazy<Dispatcher> Ui = new(() =>
    {
        Dispatcher? dispatcher = null;
        using var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(Theme("LightTheme"));
            app.Resources.MergedDictionaries.Add(Theme("Controls"));
            dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        }) { IsBackground = true, Name = "Window tests" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        return dispatcher!;
    });

    private static ResourceDictionary Theme(string name) =>
        new() { Source = new Uri($"/Groupa;component/Themes/{name}.xaml", UriKind.Relative) };

    private const int FollowWindows = 0, Korean = 1, English = 2; // the language combo box, in its order

    /// <summary>Runs the test on the window thread with a Preferences window for the saved language.</summary>
    private static void WithWindow(string savedLanguage, Action<PreferencesWindow> test)
    {
        PreferencesHelper.Save(new Preferences { Language = savedLanguage });
        Strings.SetLanguage(savedLanguage);
        try
        {
            Ui.Value.Invoke(() =>
            {
                var window = new PreferencesWindow();
                try { test(window); }
                finally { window.Close(); }
            });
        }
        finally
        {
            Strings.SetLanguage("system");
        }
    }

    /// <summary>Every text the window can show: labels, buttons, check boxes, choices, tooltips, the title.</summary>
    private static List<string> Texts(PreferencesWindow window)
    {
        var texts = new List<string> { window.Title };
        void Walk(DependencyObject node)
        {
            switch (node)
            {
                case TextBlock block: texts.Add(block.Text); break;
                case TextBox box: texts.Add(box.Text); break;
                case ComboBox combo:
                    texts.AddRange(combo.Items.Cast<object>().Select(item => item.ToString() ?? ""));
                    break;
                case ContentControl { Content: string content }: texts.Add(content); break;
            }
            if (node is FrameworkElement { ToolTip: string tip }) texts.Add(tip);
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()) Walk(child);
        }
        Walk(window);
        return texts.Where(text => text.Length > 0).ToList();
    }

    private static readonly Regex Hangul = new(@"[\uAC00-\uD7A3\u3131-\u318E]");

    private static void AssertIsEnglish(PreferencesWindow window)
    {
        // "한국어" is the Korean choice's name in every language
        var korean = Texts(window).Where(text => Hangul.IsMatch(text) && text != Strings.Ko["LangKorean"]);
        Assert.Empty(korean);
        Assert.Equal(Strings.En["Preferences"], window.Title);
        Assert.Equal(Strings.En["Save"], window.BtnSave.Content);
        Assert.Equal(Strings.En["ThemeSystem"], window.CmbTheme.Items[0].ToString());
    }

    private static void AssertIsKorean(PreferencesWindow window)
    {
        var texts = Texts(window);
        Assert.Equal(Strings.Ko["Preferences"], window.Title);
        foreach (var key in new[] { "ThemeLabel", "LanguageLabel", "Save", "Cancel", "BackgroundEnabled", "StartWithWindows",
                     "HotkeyEnabled", "UpdateCheckEnabled", "ThemeSystem", "ThemeDark", "ThemeLight",
                     "PopupPositionTaskbar", "PopupPositionCursor", "StartWithWindowsNeedsBackground" })
        {
            Assert.Contains(Strings.Ko[key], texts);
        }
    }

    [Fact]
    public void ItOpensInTheSavedLanguage()
    {
        WithWindow("ko", AssertIsKorean);
        WithWindow("en", AssertIsEnglish);
    }

    [Fact]
    public void PickingALanguageShowsItAtOnce()
    {
        WithWindow("ko", window =>
        {
            window.CmbLanguage.SelectedIndex = English;
            AssertIsEnglish(window);

            window.CmbLanguage.SelectedIndex = Korean;
            AssertIsKorean(window);
        });
    }

    [Fact]
    public void TheOtherChoicesStayAsTheyWere()
    {
        WithWindow("ko", window =>
        {
            window.CmbTheme.SelectedIndex = 2;
            window.CmbPopupPosition.SelectedIndex = 1;
            window.ChkUpdateCheck.IsChecked = false;

            window.CmbLanguage.SelectedIndex = English;

            Assert.Equal(2, window.CmbTheme.SelectedIndex);
            Assert.Equal(Strings.En["ThemeLight"], window.CmbTheme.SelectedItem.ToString());
            Assert.Equal(1, window.CmbPopupPosition.SelectedIndex);
            Assert.Equal(English, window.CmbLanguage.SelectedIndex);
            Assert.False(window.ChkUpdateCheck.IsChecked);
        });
    }

    [Fact]
    public void NothingOutsideTheWindowChangesWithoutSaving()
    {
        WithWindow("ko", window =>
        {
            string saved = File.ReadAllText(AppPaths.PreferencesPath);

            window.CmbLanguage.SelectedIndex = English;

            Assert.Equal(Strings.Ko["Save"], Strings.Get("Save")); // the rest of Groupa
            Assert.True(Strings.IsKorean);
            Assert.False(Strings.EnglishChosen);
            Assert.Equal("ko", PreferencesHelper.Load().Language);
            Assert.Equal(saved, File.ReadAllText(AppPaths.PreferencesPath));
        });

        // ...nor after the window is closed without saving
        Assert.Equal("ko", PreferencesHelper.Load().Language);
        PreferencesHelper.ResetCache();
        Assert.Equal("ko", PreferencesHelper.Load().Language);
    }

    [Fact]
    public void TheSystemChoiceShowsTheLanguageOfWindows()
    {
        WithWindow("en", window =>
        {
            var before = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("ko-KR");
                window.CmbLanguage.SelectedIndex = FollowWindows;
                AssertIsKorean(window);

                window.CmbLanguage.SelectedIndex = English;
                CultureInfo.CurrentUICulture = new CultureInfo("en-US");
                window.CmbLanguage.SelectedIndex = FollowWindows;
                AssertIsEnglish(window);
            }
            finally
            {
                CultureInfo.CurrentUICulture = before;
            }
        });
    }

    [Fact]
    public void WhatTheUpdateCheckFoundIsSaidAgainInTheNewLanguage()
    {
        WithWindow("ko", window =>
        {
            // As after "check now" with nothing newer
            typeof(PreferencesWindow)
                .GetMethod("ShowUpdateStatus", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(window, new object?[] { "UpdateUpToDate", null });
            Assert.Equal(Strings.Ko["UpdateUpToDate"], window.TxtUpdateStatus.Text);

            window.CmbLanguage.SelectedIndex = English;

            Assert.Equal(Strings.En["UpdateUpToDate"], window.TxtUpdateStatus.Text);
            Assert.Equal(Visibility.Visible, window.TxtUpdateStatus.Visibility);
        });
    }

    // === The hotkey box: a key that is not taken says why ===

    [Fact]
    public void AKeyAloneIsNotTakenAndTheBoxSaysWhy()
    {
        WithWindow("ko", window =>
        {
            Assert.Equal(Visibility.Collapsed, window.TxtHotkeyError.Visibility);

            Assert.True(window.HotkeyKeyPressed(Key.G, ModifierKeys.None));
            Assert.Equal(Visibility.Visible, window.TxtHotkeyError.Visibility);
            Assert.Equal(Strings.Ko["HotkeyNeedsModifier"], window.TxtHotkeyError.Text);

            // In the language picked meanwhile, too
            window.CmbLanguage.SelectedIndex = English;
            Assert.Equal(Strings.En["HotkeyNeedsModifier"], window.TxtHotkeyError.Text);
        });
    }

    [Fact]
    public void ACombinationIsTakenAndTheNoteGoes()
    {
        WithWindow("en", window =>
        {
            window.HotkeyKeyPressed(Key.D5, ModifierKeys.None);
            Assert.Equal(Visibility.Visible, window.TxtHotkeyError.Visibility);

            Assert.True(window.HotkeyKeyPressed(Key.K, ModifierKeys.Control | ModifierKeys.Alt));
            Assert.Equal(Visibility.Collapsed, window.TxtHotkeyError.Visibility);
            Assert.Equal("", window.TxtHotkeyError.Text);
        });
    }

    [Fact]
    public void TheWindowsKeyIsNotTakenAndTheBoxSaysWhy()
    {
        // WPF leaves it out of Keyboard.Modifiers, so the box adds it from the key's own state
        Assert.Equal(ModifierKeys.Windows, PreferencesWindow.WithWindowsKey(ModifierKeys.None, true));
        Assert.Equal(ModifierKeys.Windows | ModifierKeys.Shift,
            PreferencesWindow.WithWindowsKey(ModifierKeys.Shift, true));
        Assert.Equal(ModifierKeys.Control, PreferencesWindow.WithWindowsKey(ModifierKeys.Control, false));

        WithWindow("en", window =>
        {
            string Field(string name) => (string)typeof(PreferencesWindow)
                .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(window)!;
            var (modifiers, key) = (Field("_hotkeyModifiers"), Field("_hotkeyKey"));

            // Said as soon as the key itself goes down: Windows may keep the rest (Win+K, Win+E) to itself
            Assert.True(window.HotkeyKeyPressed(Key.LWin, ModifierKeys.Windows));
            Assert.Equal(Strings.En["HotkeyNoWinKey"], window.TxtHotkeyError.Text);
            Assert.Equal(Visibility.Visible, window.TxtHotkeyError.Visibility);

            // With other modifiers too, nothing is taken: not even the combination without Win
            Assert.True(window.HotkeyKeyPressed(Key.K, ModifierKeys.Windows | ModifierKeys.Shift));
            Assert.True(window.HotkeyKeyPressed(Key.K, ModifierKeys.Windows | ModifierKeys.Control));
            Assert.Equal(Strings.En["HotkeyNoWinKey"], window.TxtHotkeyError.Text);
            Assert.Equal((modifiers, key), (Field("_hotkeyModifiers"), Field("_hotkeyKey")));

            // A combination that is taken ends the note
            Assert.True(window.HotkeyKeyPressed(Key.K, ModifierKeys.Control | ModifierKeys.Alt));
            Assert.Equal("Ctrl+Alt", Field("_hotkeyModifiers"));
            Assert.NotEqual(Strings.En["HotkeyNoWinKey"], window.TxtHotkeyError.Text);
        });
    }

    [Fact]
    public void KeysThatAreNotAChoiceSayNothing()
    {
        WithWindow("en", window =>
        {
            // A modifier on its way down, Esc (leaves the box), Tab (moves on, and is left to the window)
            Assert.True(window.HotkeyKeyPressed(Key.LeftCtrl, ModifierKeys.Control));
            Assert.True(window.HotkeyKeyPressed(Key.Escape, ModifierKeys.None));
            Assert.False(window.HotkeyKeyPressed(Key.Tab, ModifierKeys.None));
            Assert.False(window.HotkeyKeyPressed(Key.Tab, ModifierKeys.Shift));
            Assert.Equal(Visibility.Collapsed, window.TxtHotkeyError.Visibility);
        });
    }
}

public class StringsInALanguageTests
{
    [Theory]
    [InlineData("ko")]
    [InlineData("en")]
    public void ATextCanBeAskedForInALanguage(string language)
    {
        var table = language == "ko" ? Strings.Ko : Strings.En;
        Assert.Equal(table["Cancel"], Strings.Get("Cancel", language));
        Assert.Equal("NoSuchText", Strings.Get("NoSuchText", language));
    }

    [Theory]
    [InlineData("system")]
    [InlineData("")]
    [InlineData(null)]
    public void WithoutALanguageItIsTheOneOfWindows(string? language)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("ko-KR");
            Assert.Equal(Strings.Ko["Cancel"], Strings.Get("Cancel", language));
            CultureInfo.CurrentUICulture = new CultureInfo("fr-FR");
            Assert.Equal(Strings.En["Cancel"], Strings.Get("Cancel", language));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
