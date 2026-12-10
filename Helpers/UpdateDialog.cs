using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using ProgressBar = System.Windows.Controls.ProgressBar;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Small progress window for installing an update: downloads and swaps the exe as soon as it opens
/// (the user already clicked "Update" in the popup). Cancel works until the exe is swapped; a failure
/// stays on screen with a button to the release page, and leaves the current version in place.
/// </summary>
public static class UpdateDialog
{
    /// <returns>True if the new exe is in place: the caller restarts the app.</returns>
    public static bool Run(UpdateInfo info)
    {
        var app = Application.Current;
        Brush Res(string key) => (Brush)app.FindResource(key);

        bool installed = false;
        bool running = true; // download/swap task still in flight
        using var cancel = new CancellationTokenSource();

        var dlg = new Window
        {
            Title = Strings.Get("UpdateTitle"),
            Width = 380,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = Res("EditorWindowBg"),
            Topmost = true, // opened from the popup, which has just closed: there is no owner window
        };
        dlg.SourceInitialized += (_, _) => DwmHelper.ApplyTitleBarTheme(dlg);

        var root = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };

        var header = new DockPanel();
        var icon = new TextBlock
        {
            Text = "", // Download
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = 24,
            Margin = new Thickness(0, 0, 14, 0),
            VerticalAlignment = VerticalAlignment.Top,
            Foreground = Res("EditorAccent"),
        };
        DockPanel.SetDock(icon, Dock.Left);
        header.Children.Add(icon);

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock
        {
            Text = string.Format(Strings.Get("UpdateHeading"), info.Version.ToString(3)),
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = Res("ItemForeground"),
        });
        var status = new TextBlock
        {
            Text = Strings.Get("UpdateDownloading"),
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 13,
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = Res("EditorSecondaryText"),
        };
        texts.Children.Add(status);
        header.Children.Add(texts);
        root.Children.Add(header);

        var bar = new ProgressBar { Minimum = 0, Maximum = 1, Margin = new Thickness(0, 16, 0, 0) };
        root.Children.Add(bar);

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0),
        };
        Button MakeButton(string label) => new()
        {
            Content = label,
            MinWidth = 80,
            Height = 30,
            Padding = new Thickness(12, 0, 12, 0),
            Style = (Style)app.FindResource("EditorButton"),
        };
        var releaseButton = MakeButton(Strings.Get("UpdateOpenReleasePage"));
        releaseButton.Margin = new Thickness(0, 0, 8, 0);
        releaseButton.Visibility = Visibility.Collapsed;
        releaseButton.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(info.ReleaseUrl) { UseShellExecute = true }); } catch { }
            dlg.Close();
        };
        var closeButton = MakeButton(Strings.Get("Cancel"));
        closeButton.IsCancel = true; // Esc
        closeButton.Click += (_, _) => dlg.Close();
        buttonRow.Children.Add(releaseButton);
        buttonRow.Children.Add(closeButton);
        root.Children.Add(buttonRow);
        dlg.Content = root;

        // Closing while the task runs only requests cancellation; the window closes when the task has
        // actually stopped, so the caller always learns whether the exe was swapped.
        dlg.Closing += (_, e) =>
        {
            if (!running) return;
            e.Cancel = true;
            cancel.Cancel();
            status.Text = Strings.Get("UpdateCancelling");
            closeButton.IsEnabled = false;
        };

        void CloseQuietly()
        {
            try { dlg.Close(); } catch { } // already closed by the user
        }

        void ShowFailure(string message)
        {
            status.Text = message + "\n" + Strings.Get("UpdateManualHint");
            status.Foreground = Res("ItemForeground");
            bar.Visibility = Visibility.Collapsed;
            releaseButton.Visibility = Visibility.Visible;
            closeButton.Content = Strings.Get("Close");
            closeButton.IsEnabled = true;
            closeButton.Focus();
        }

        dlg.Loaded += async (_, _) =>
        {
            dlg.Activate();
            // Progress<T> is created here, on the UI thread, so its callbacks arrive on the UI thread
            var progress = new Progress<double>(value => bar.Value = value);
            try
            {
                await Task.Run(() => UpdateInstaller.InstallAsync(info, progress, cancel.Token));
                installed = true;
                running = false;
                bar.Value = 1;
                status.Text = Strings.Get("UpdateRestarting");
                closeButton.IsEnabled = false;
                await Task.Delay(700); // long enough to read
                CloseQuietly();
            }
            catch (OperationCanceledException)
            {
                running = false;
                CloseQuietly();
            }
            catch (UpdateException ex)
            {
                running = false;
                ShowFailure(Strings.Get(ex.Reason switch
                {
                    UpdateFailure.Download => "UpdateErrDownload",
                    UpdateFailure.Verify => "UpdateErrVerify",
                    _ => "UpdateErrWrite",
                }));
            }
            catch
            {
                running = false;
                ShowFailure(Strings.Get("UpdateErrOther"));
            }
        };

        dlg.ShowDialog();
        return installed;
    }
}
