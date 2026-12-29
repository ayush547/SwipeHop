using System.Diagnostics;

namespace SwipeHop;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        bool atSignIn = args.Contains(SettingsWindow.StartupArgument);
        using var openedAgain = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SwipeHop.OpenedAgain", out bool first);
        if (!first)
        {
            if (atSignIn) return;
            // Only the app the user just opened may take focus, so pass that on to the running one.
            Native.AllowSetForegroundWindow(Native.ASFW_ANY);
            openedAgain.Set();
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);
        // The default is a crash dialog, which would interrupt whatever app the user is in.
        Application.ThreadException += (_, e) => Log.Write(e.Exception.ToString());

        var glow = new EdgeGlow();
        var switcher = new WindowSwitcher(glow);
        var shell = new ShellGestures(glow);
        var detector = new SwipeDetector();
        var touchpad = new Touchpad();
        touchpad.Frame += contacts =>
        {
            var swipe = detector.Process(contacts, Environment.TickCount64);
            // Otherwise both Windows and SwipeHop would act on it.
            if (swipe == Swipe.None || Touchpad.WindowsHandlesSwipes()) return;
            switch (swipe)
            {
                case Swipe.Left: Step(1); break;
                case Swipe.Right: Step(-1); break;
                case Swipe.Up: shell.Up(); break;
                case Swipe.Down: shell.Down(); break;
            }
        };

        void Step(int step)
        {
            // Windows can't be switched from behind Task View.
            if (ShellGestures.IsTaskViewOpen()) return;
            // The window follows the fingers, while switching brings in the one from the other side.
            if (Native.GetAsyncKeyState((int)Keys.ShiftKey) < 0) switcher.Move(-step);
            else if (!shell.RestoreFromDesktop()) switcher.Switch(step);
        }

        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings", null, (_, _) => SettingsWindow.Open());
        menu.Items.Add("Open log", null, (_, _) =>
            Process.Start(new ProcessStartInfo(Log.FilePath) { UseShellExecute = true })?.Dispose());
        menu.Items.Add("Exit", null, (_, _) => Application.Exit());
        using var icon = new NotifyIcon
        {
            Icon = SettingsWindow.LoadIcon(SystemInformation.SmallIconSize),
            Text = "SwipeHop",
            ContextMenuStrip = menu,
            Visible = true,
        };

        icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) SettingsWindow.Open();
        };

        var ui = SynchronizationContext.Current!;
        ThreadPool.RegisterWaitForSingleObject(openedAgain,
            (_, _) => ui.Post(_ => SettingsWindow.Open(), null), null, Timeout.Infinite, executeOnlyOnce: false);

        bool found = touchpad.Start();
        // At sign-in, stay out of the way unless something needs fixing.
        if (!atSignIn)
        {
            if (Native.AnimationsEnabled()) Splash.Show(SettingsWindow.Open);
            else SettingsWindow.Open();
        }
        else if (!SettingsWindow.IsWindowsSupported || Touchpad.WindowsHandlesSwipes())
            SettingsWindow.Open();
        else if (!found)
            icon.ShowBalloonTip(5000, "SwipeHop", "No precision touchpad was found.", ToolTipIcon.Warning);

        Application.Run();
    }
}
