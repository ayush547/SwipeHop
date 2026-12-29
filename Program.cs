using System.Diagnostics;

namespace SwipeHop;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\SwipeHop", out bool first);
        if (!first) return;

        ApplicationConfiguration.Initialize();
        // The default is a crash dialog, which would interrupt whatever app the user is in.
        Application.ThreadException += (_, e) => Log.Write(e.Exception.ToString());

        var glow = new EdgeGlow();
        var switcher = new WindowSwitcher(glow);
        var shell = new ShellGestures(glow);
        var detector = new SwipeDetector();
        var touchpad = new Touchpad();
        touchpad.Frame += contacts =>
        {
            switch (detector.Process(contacts, Environment.TickCount64))
            {
                case Swipe.Left: Step(1); break;
                case Swipe.Right: Step(-1); break;
                case Swipe.Up: shell.Up(); break;
                case Swipe.Down: shell.Down(); break;
            }
        };

        void Step(int step)
        {
            if (!shell.RestoreFromDesktop()) switcher.Switch(step);
        }

        var menu = new ContextMenuStrip();
        menu.Items.Add("Touchpad settings", null, (_, _) => Open("ms-settings:devices-touchpad"));
        menu.Items.Add("Open log", null, (_, _) => Open(Log.FilePath));
        menu.Items.Add("Exit", null, (_, _) => Application.Exit());
        using var icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "SwipeHop",
            ContextMenuStrip = menu,
            Visible = true,
        };

        if (!touchpad.Start())
            icon.ShowBalloonTip(5000, "SwipeHop", "No precision touchpad was found.", ToolTipIcon.Warning);

        Application.Run();
    }

    static void Open(string target) =>
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
}
