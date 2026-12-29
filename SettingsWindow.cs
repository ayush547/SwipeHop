using System.Diagnostics;
using System.Drawing.Drawing2D;
using Microsoft.Win32;
using static SwipeHop.Native;

namespace SwipeHop;

/// <summary>Checks that SwipeHop can work on this PC, shows the gestures and offers to start with Windows.</summary>
sealed class SettingsWindow : Form
{
    const string AppKey = @"HKEY_CURRENT_USER\SOFTWARE\SwipeHop";
    const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>The content area at 100% scaling.</summary>
    public static readonly Size DesignSize = new(440, 498);

    public const string StartupArgument = "--startup";

    static readonly string StartCommand = $"\"{Environment.ProcessPath}\" {StartupArgument}";
    static SettingsWindow? _open;

    readonly Panel _checkPage = new() { Bounds = new(0, 0, 440, 420) };
    readonly Panel _fixPage = new() { Bounds = new(0, 0, 440, 420) };
    readonly Panel _gesturePage = new() { Bounds = new(0, 0, 440, 420) };
    readonly PictureBox _logo = new() { Image = LoadLogo(), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new(184, 24, 72, 72) };
    readonly Label _title = Title("", 112);
    readonly Label _summary = MakeLabel(new(30, 156, 380, 24), 10.5f, Theme.Muted, ContentAlignment.MiddleCenter);
    readonly Label _verdict = MakeLabel(new(20, 384, 400, 28), 12, Theme.Good, ContentAlignment.MiddleCenter, "Segoe UI Semibold");
    readonly CheckRow _windows, _touchpad;
    readonly CheckBox _startup = new() { Text = "Start SwipeHop with Windows", AutoSize = true, Location = new(42, 371) };
    readonly Label _startupNote = MakeLabel(new(42, 397, 378, 22), 9.5f, Theme.Muted);
    readonly RoundedButton _button = new() { Bounds = new(40, 432, 360, 42) };
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    bool _welcomed;
    Action _next = () => { };

    public static bool IsWindowsSupported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);

    public static void Open()
    {
        if (_open is null)
        {
            _open = new SettingsWindow(IsSetUp);
            _open.FormClosed += (_, _) => _open = null;
            _open.Show();
        }
        if (_open.WindowState == FormWindowState.Minimized) _open.WindowState = FormWindowState.Normal;
        _open.Activate();
    }

    public SettingsWindow(bool isSetUp)
    {
        SuspendLayout();
        AutoScaleDimensions = new(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = DesignSize;
        Text = "SwipeHop";
        Icon = LoadIcon(SystemInformation.IconSize);
        Font = new Font("Segoe UI", 10);
        BackColor = Theme.Back;
        ForeColor = Theme.Text;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        _checkPage.Controls.Add(_logo);
        _checkPage.Controls.Add(_title);
        _checkPage.Controls.Add(_summary);
        _checkPage.Controls.Add(_verdict);
        _windows = new(_checkPage, 218);
        _touchpad = new(_checkPage, 302);

        _fixPage.Controls.Add(Title("One setting to change", 14));
        _fixPage.Controls.Add(Note("Windows reacts to the same swipes, so turn its own off.", 54, 22));
        _fixPage.Controls.Add(new TouchpadSteps { Bounds = new(40, 88, 360, 262) });
        _fixPage.Controls.Add(Note("This page moves on by itself once it's done.\nIf you ever remove SwipeHop, turn the setting back on.", 362, 44));

        _gesturePage.Controls.Add(Title("Swipe with three fingers", 14));
        _gesturePage.Controls.Add(Note("Minimized apps are skipped. Restore one to include it.", 54, 22));
        _gesturePage.Controls.Add(new GestureDemo { Bounds = new(40, 86, 360, 280) });
        _gesturePage.Controls.Add(_startup);
        _gesturePage.Controls.Add(_startupNote);
        _startup.Checked = !isSetUp || StartsWithWindows;
        _startup.CheckedChanged += (_, _) => ShowStartupNote();
        ShowStartupNote();

        _button.Click += (_, _) => _next();
        AcceptButton = _button;
        Controls.AddRange([_button, _checkPage, _fixPage, _gesturePage]);
        ResumeLayout(false);
        PerformLayout();

        _welcomed = isSetUp;
        _timer.Tick += (_, _) => CheckDevice();
        _timer.Start();
        CheckDevice();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Blends the title bar into the window. Older Windows versions ignore it.
        int color = ColorTranslator.ToWin32(BackColor);
        DwmSetWindowAttribute(Handle, DWMWA_CAPTION_COLOR, ref color, sizeof(int));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _logo.Image?.Dispose();
            Icon?.Dispose();
        }
        base.Dispose(disposing);
    }

    // The icon can't be used for this: Icon doesn't find its 256-pixel picture and returns a small one.
    public static Bitmap LoadLogo()
    {
        using var stream = typeof(SettingsWindow).Assembly.GetManifestResourceStream("SwipeHop.png")!;
        using var image = Image.FromStream(stream);
        return new Bitmap(image);
    }

    public static Icon LoadIcon(Size size)
    {
        using var stream = typeof(SettingsWindow).Assembly.GetManifestResourceStream("SwipeHop.ico")!;
        return new Icon(stream, size);
    }

    void CheckDevice() => ShowStatus(IsWindowsSupported, Touchpad.IsConnected(), Touchpad.WindowsHandlesSwipes());

    void ShowStatus(bool windows, bool touchpad, bool conflict)
    {
        bool canWork = windows && touchpad;
        _title.Text = canWork ? "Welcome to SwipeHop" : "SwipeHop can't run here yet";
        _summary.Text = canWork ? "We checked your PC, and it has everything needed." : "This PC is missing something SwipeHop needs.";
        _verdict.Text = canWork ? "Yay, this PC can run SwipeHop!" : "";
        _windows.Set(windows, "Windows 11",
            windows ? "Installed." : "This PC has an older version of Windows. SwipeHop will work after an upgrade to Windows 11.");
        _touchpad.Set(touchpad, "Precision touchpad",
            touchpad ? "Found. It can track three fingers."
                : "Not found. Connect it if it's external. For a built-in one, the laptop's maker may offer a precision touchpad driver.");

        var page = !canWork || !_welcomed ? _checkPage : conflict ? _fixPage : _gesturePage;
        foreach (var each in new[] { _checkPage, _fixPage, _gesturePage }) each.Visible = each == page;
        // Setting TopMost brings the window forward even when nothing changes, which would close the tray menu.
        if (TopMost && page != _fixPage) TopMost = false;

        (_button.Text, _next) = !canWork ? ("Exit SwipeHop", Application.Exit)
            : page == _checkPage ? ("Next", Continue)
            : page == _fixPage ? ("Open touchpad settings", OpenTouchpadSettings)
            : ("Done", (Action)Save);
    }

    void ShowStartupNote() => (_startupNote.Text, _startupNote.ForeColor) = _startup.Checked
        ? ("Your swipes will be ready each time you sign in.", Theme.Muted)
        : ("After a restart, no swipes will work until you open SwipeHop.", Theme.Warning);

    void Continue()
    {
        _welcomed = true;
        CheckDevice();
    }

    void OpenTouchpadSettings()
    {
        // Keeps the steps in sight beside the Settings app until the setting is changed.
        var area = Screen.FromControl(this).WorkingArea;
        Location = new(area.Right - Width - 16, area.Top + (area.Height - Height) / 2);
        TopMost = true;
        Process.Start(new ProcessStartInfo("ms-settings:devices-touchpad") { UseShellExecute = true })?.Dispose();
    }

    void Save()
    {
        StartsWithWindows = _startup.Checked;
        Registry.SetValue(AppKey, "SetUp", 1);
        Close();
    }

    // The welcome page shows until the user has finished setup once.
    static bool IsSetUp => Registry.GetValue(AppKey, "SetUp", null) is 1;

    static bool StartsWithWindows
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return StartCommand.Equals(key?.GetValue("SwipeHop") as string, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue("SwipeHop", StartCommand);
            else key.DeleteValue("SwipeHop", throwOnMissingValue: false);
        }
    }

    static Label Title(string text, int y)
    {
        var label = MakeLabel(new(10, y, 420, 40), 18, Theme.Text, ContentAlignment.MiddleCenter, "Segoe UI Semibold");
        label.Text = text;
        return label;
    }

    static Label Note(string text, int y, int height)
    {
        var label = MakeLabel(new(20, y, 400, height), 9.5f, Theme.Muted, ContentAlignment.MiddleCenter);
        label.Text = text;
        return label;
    }

    static Label MakeLabel(Rectangle bounds, float size, Color color,
        ContentAlignment align = ContentAlignment.TopLeft, string font = "Segoe UI") => new()
    {
        Bounds = bounds,
        Font = new Font(font, size),
        ForeColor = color,
        TextAlign = align,
        UseMnemonic = false,
    };

    sealed class CheckRow
    {
        readonly Label _icon, _title, _detail;

        public CheckRow(Control page, int y)
        {
            _icon = MakeLabel(new(38, y, 34, 30), 15, Theme.Text, font: "Segoe MDL2 Assets");
            _title = MakeLabel(new(78, y - 2, 330, 22), 10.5f, Theme.Text, font: "Segoe UI Semibold");
            _detail = MakeLabel(new(78, y + 21, 330, 41), 9.5f, Theme.Muted);
            page.Controls.AddRange([_icon, _title, _detail]);
        }

        public void Set(bool pass, string title, string detail)
        {
            (_icon.Text, _icon.ForeColor) = pass ? ("\uE930", Theme.Good) : ("\uEA39", Theme.Bad);
            _title.Text = title;
            _detail.Text = detail;
        }
    }

    sealed class RoundedButton : Button
    {
        bool _hover;

        public RoundedButton()
        {
            Font = new Font("Segoe UI Semibold", 10.5f);
            FlatStyle = FlatStyle.Flat; // Dark mode skips OnPaint for the standard style.
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent!.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = DeviceDpi / 96f;
            using var shape = Theme.Rounded(new(1, 1, Width - 3, Height - 3), 8 * scale);
            using var fill = new SolidBrush(_hover ? ControlPaint.Light(Theme.Accent, 0.25f) : Theme.Accent);
            g.FillPath(fill, shape);
            if (Focused && ShowFocusCues)
            {
                using var ring = new Pen(Theme.Text, 2 * scale);
                g.DrawPath(ring, shape);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

static class Theme
{
    static readonly bool Dark = Application.IsDarkModeEnabled;

    public static readonly Color
        Back = Dark ? Color.FromArgb(28, 28, 30) : Color.FromArgb(251, 251, 252),
        Card = Dark ? Color.FromArgb(42, 43, 46) : Color.FromArgb(238, 241, 245),
        Text = Dark ? Color.FromArgb(245, 245, 245) : Color.FromArgb(26, 28, 32),
        Muted = Dark ? Color.FromArgb(172, 176, 182) : Color.FromArgb(92, 98, 108),
        Accent = Color.FromArgb(11, 107, 211),
        Finger = Dark ? Color.FromArgb(96, 170, 255) : Accent,
        Good = Dark ? Color.FromArgb(76, 201, 160) : Color.FromArgb(12, 138, 108),
        Warning = Dark ? Color.FromArgb(255, 190, 80) : Color.FromArgb(170, 95, 0),
        Bad = Dark ? Color.FromArgb(255, 120, 120) : Color.FromArgb(200, 40, 50);

    public static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        path.AddRoundedRectangle(bounds, new SizeF(radius * 2, radius * 2));
        return path;
    }

    public static void FillBox(Graphics g, RectangleF r, Color color, float opacity, float radius)
    {
        using var path = Rounded(r, radius);
        Fill(g, path, Color.FromArgb((int)(255 * opacity), color));
    }

    public static void Fill(Graphics g, GraphicsPath path, Color color)
    {
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }
}
