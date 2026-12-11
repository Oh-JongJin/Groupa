using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Last line of defence against exceptions nothing else caught, so the resident instance (and with it the
/// global hotkey) does not just vanish without a word. Every such exception is written to error.log.
/// <list type="bullet">
/// <item>On the UI thread it is swallowed and Groupa keeps running, unless it keeps happening (the app is
/// stuck failing) or startup itself failed.</item>
/// <item>On any other thread the process cannot survive it. Like a fatal UI error, it then ends the process;
/// a resident instance first starts a replacement, which comes up quietly in the tray and says so.</item>
/// </list>
/// Crashes the runtime does not report (stack overflow, native faults) cannot be caught here.
/// </summary>
public static class CrashHandler
{
    /// <summary>Passed (with the crashed process id) to the replacement instance.</summary>
    public const string RecoveredArg = "--recovered";

    // A process that fails this soon after starting is not restarted: the new one would most likely fail
    // the same way, over and over.
    private static readonly TimeSpan MinUptimeForRestart = TimeSpan.FromMinutes(1);
    // An instance that was itself started by a restart must run longer before it is restarted again: a bug
    // that strikes a minute or two after every start would otherwise restart (and notify) forever.
    private static readonly TimeSpan MinUptimeForRepeatedRestart = TimeSpan.FromMinutes(10);

    // More UI-thread exceptions than this within the window: something throws on every input or layout
    // pass, so swallowing them would leave a broken app writing to the log forever.
    private const int MaxUiErrors = 5;
    private static readonly TimeSpan UiErrorWindow = TimeSpan.FromSeconds(10);

    private const long MaxLogBytes = 512 * 1024;

    private static readonly DateTime _startedUtc = DateTime.UtcNow;
    private static readonly Queue<DateTime> _recentUiErrors = new();
    private static readonly object _logLock = new();
    private static int _fatal;

    /// <summary>Whether a fatal error should start a replacement (the instance is resident in the tray).</summary>
    public static Func<bool>? ShouldRestart { get; set; }

    /// <summary>Runs on the UI thread before a fatal exit: hide the tray icon so no dead icon is left behind.</summary>
    public static Action? BeforeExit { get; set; }

    /// <summary>Set once startup has finished: a UI error before that leaves no usable app behind.</summary>
    public static bool StartupCompleted { get; set; }

    /// <summary>This instance was started by a restart (<see cref="RecoveredArg"/>).</summary>
    public static bool Recovered { get; set; }

    public static void Install(Application app)
    {
        app.DispatcherUnhandledException += OnDispatcherException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainException;
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log("Unobserved task exception (ignored)", e.Exception);
            e.SetObserved();
        };

        // The tray icon and its menu are WinForms: an exception in one of their handlers would otherwise
        // bring up the WinForms "unhandled exception" dialog. Must be set before any WinForms window exists.
        try { System.Windows.Forms.Application.SetUnhandledExceptionMode(System.Windows.Forms.UnhandledExceptionMode.CatchException); }
        catch { }
        System.Windows.Forms.Application.ThreadException += (_, e) => Log("Tray icon exception (ignored)", e.Exception);
    }

    private static void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;

        if (!StartupCompleted)
        {
            Fail("UI thread exception during startup", e.Exception);
            return;
        }

        var now = DateTime.UtcNow;
        _recentUiErrors.Enqueue(now);
        while (_recentUiErrors.Count > 0 && now - _recentUiErrors.Peek() > UiErrorWindow)
            _recentUiErrors.Dequeue();
        if (_recentUiErrors.Count > MaxUiErrors)
        {
            Fail($"UI thread exception, more than {MaxUiErrors} in {UiErrorWindow.TotalSeconds:0} s", e.Exception);
            return;
        }

        Log("UI thread exception (ignored)", e.Exception);

        // Without background mode the process only lives while one of its windows is open. If the error
        // came between closing one and opening the next, nothing would ever end it: do that now.
        var app = Application.Current;
        app?.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            try
            {
                if (!App.BackgroundMode && !app.Windows.Cast<Window>().Any(w => w.IsVisible))
                    app.Shutdown();
            }
            catch { }
        });
    }

    private static void OnDomainException(object sender, UnhandledExceptionEventArgs e)
    {
        // The runtime ends the process after this handler: restart (if resident) and exit on our terms
        Fail("Unhandled exception", e.ExceptionObject as Exception);
    }

    /// <summary>Log, start a replacement if the instance was resident, and end this process.</summary>
    private static void Fail(string what, Exception? ex)
    {
        if (Interlocked.Exchange(ref _fatal, 1) != 0)
        {
            Log(what + " (while already exiting)", ex);
            return;
        }

        bool restart = false;
        string outcome = " - Groupa exits";
        try
        {
            if (ShouldRestart?.Invoke() == true)
            {
                var minUptime = Recovered ? MinUptimeForRepeatedRestart : MinUptimeForRestart;
                restart = DateTime.UtcNow - _startedUtc >= minUptime;
                outcome = restart ? " - restarting Groupa"
                    : $" - Groupa exits (not restarted: it ran less than {minUptime.TotalMinutes:0} min"
                      + (Recovered ? " after the last restart)" : ")");
            }
        }
        catch { }
        Log(what + outcome, ex);

        RunBeforeExit();

        if (restart)
        {
            try
            {
                var exePath = UpdateInstaller.ExePath;
                Process.Start(new ProcessStartInfo(exePath)
                {
                    Arguments = $"{RecoveredArg} {Environment.ProcessId}",
                    WorkingDirectory = Path.GetDirectoryName(exePath) ?? "",
                    UseShellExecute = false,
                })?.Dispose();
            }
            catch (Exception startError)
            {
                Log("Could not restart Groupa", startError);
            }
        }

        // The replacement waits for this process to be gone (its single-instance mutex, hotkey and signal
        // events go with it), see UpdateInstaller.WaitForPreviousInstance.
        Environment.Exit(1);
    }

    private static void RunBeforeExit()
    {
        var action = BeforeExit;
        var dispatcher = Application.Current?.Dispatcher;
        if (action == null || dispatcher == null) return;
        try
        {
            if (dispatcher.CheckAccess())
                action();
            else
                dispatcher.Invoke(action, DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromSeconds(1));
        }
        catch { }
    }

    /// <summary>Append an entry to error.log (kept under about 512 KB; the previous file is error.old.log).</summary>
    public static void Log(string what, Exception? ex)
    {
        try
        {
            lock (_logLock)
            {
                var path = AppPaths.ErrorLogPath;
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxLogBytes)
                    File.Move(path, AppPaths.ErrorLogOldPath, overwrite: true);

                var text = new StringBuilder()
                    .Append("==== ").Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"))
                    .Append(" | Groupa ").Append(UpdateChecker.CurrentVersionText)
                    .Append(" | pid ").Append(Environment.ProcessId)
                    .Append(" | ").Append(what).AppendLine()
                    .AppendLine(ex?.ToString() ?? "(no exception object)")
                    .AppendLine()
                    .ToString();
                File.AppendAllText(path, text, Encoding.UTF8);
            }
        }
        catch { } // nothing more can be done
    }
}
