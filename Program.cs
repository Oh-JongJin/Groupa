using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace JumpListLauncher;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // 1. Ultra-fast single-instance check BEFORE loading WPF / XAML / Themes
        // If Groupa is already running in background mode, forward the request (show popup, or a
        // jump-list command such as --clear-cache) in ~1ms and exit immediately.
        if (Helpers.InstanceSignals.TrySignal(args))
        {
            // After the signal, so the popup doesn't wait for it: if the exe was moved while Groupa kept
            // running, the "Start with Windows" entry still points at the old place
            Helpers.Autostart.RepairAfterMove();
            return;
        }

        // 2. Normal startup: run full WPF App
        RunApp();
    }

    // Kept in a separate non-inlined method so that Main itself never references WPF types:
    // the signal-and-exit path above then doesn't load PresentationFramework & co. at all.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RunApp()
    {
        var app = new App();
        Helpers.CrashHandler.Install(app);
        app.InitializeComponent();
        app.Run();
    }
}
