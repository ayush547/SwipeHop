using System.Diagnostics;
using System.Drawing.Drawing2D;
using Microsoft.Win32;
using static SwipeHop.Native;

namespace SwipeHop;

/// <summary>Checks that SwipeHop can work on this PC, shows the gestures and offers to start with Windows.</summary>
sealed class SettingsWindow : Form
{
    const string AppKey = @"HKEY_CURRENT_USER\SOFTWARE\SwipeHop";

    /// <summary>The content area at 100% scaling.</summary>
    public static readonly Size DesignSize = new(440, 498);

    const string MinimizedNote = "Minimized apps are skipped. Restore one to include it.";

    static SettingsWindow? _open;

    enum Page { Check, Touchpad, Gestures, Finish, Settings }

    const int Edge = 24, RowWidth = 392;

    readonly Dictionary<Page, Panel> _pages = Enum.GetValues<Page>().ToDictionary(page => page, _ => new Panel { Bounds = new(0, 0, 440, 436), Visible = false });
    readonly Bitmap _logo = LoadLogo();
    readonly Label _title = Title("", 92);
    readonly Label _summary = Note("", 130, 22);
    readonly Label _verdict = MakeLabel(new(Edge - 3, 364, RowWidth, 28), 11, Theme.Good, "Segoe UI Semibold");
    readonly InfoRow _windows = new() { Bounds = new(Edge, 168, RowWidth, 88) }, _touchpad = new() { Bounds = new(Edge, 264, RowWidth, 88) };
    readonly SwitchRow _startup = new() { Size = new(RowWidth, 68) };
    readonly Label _progress = MakeLabel(new(Edge - 3, 450, 100, 22), 9.5f, Theme.Muted);
    readonly RoundedButton _button = new() { Bounds = new(296, 442, 120, 34) };
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    readonly bool _isSetUp;
    // Where the user is, although a missing requirement or Windows' own swipes take over the window until fixed.
    Page _page;
    bool _touchpadStep;
    Action _next = () => { };

    public static bool IsWindowsSupported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);

    public static void Open()
    {
        if (_open is null)
        {
            // After an update, the entry may still start an older copy in another folder.
            if (Startup.IsEnabled) Startup.TrySet(true);
            _open = new SettingsWindow(IsSetUp);
            _open.FormClosed += (_, _) => _open = null;
            _open.Show();
        }
        if (_open.WindowState == FormWindowState.Minimized) _open.WindowState = FormWindowState.Normal;
        // Form.Activate opens it behind other windows if the user clicked or typed during the splash.
        WindowSwitcher.Activate(_open.Handle);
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

        _pages[Page.Check].Controls.AddRange([Logo(), _title, _summary, _windows, _touchpad, _verdict]);

        _pages[Page.Touchpad].Controls.AddRange([
            Title("One setting to change", 20),
            Note("Windows reacts to the same swipes, so turn its own off.", 58, 22),
            new TouchpadSteps { Bounds = new(Edge, 90, RowWidth, 285) },
            Note("This page moves on by itself once it's done.\nIf you ever remove SwipeHop, turn the setting back on.", 386, 44)]);

        _pages[Page.Gestures].Controls.AddRange([
            Title("Swipe with three fingers", 20),
            new GestureDemo { Bounds = new(Edge, 66, RowWidth, 305) },
            Note(MinimizedNote, 384, 22)]);

        _pages[Page.Finish].Controls.AddRange([
            Logo(),
            Title("You're all set", 92),
            Note("SwipeHop runs quietly near the clock.\nClick its icon to open settings.", 130, 44)]);

        var status = new InfoRow { Bounds = new(Edge, 72, RowWidth, 68) };
        status.Set(true, "Swipes are working", "Touchpad found, and Windows' own swipes are off.");
        var guide = new LinkRow("Show gestures", "See the guide again.") { Bounds = new(Edge, 224, RowWidth, 68) };
        guide.Click += (_, _) => GoTo(Page.Gestures);
        _pages[Page.Settings].Controls.AddRange([Title("Settings", 20), status, guide, Note(MinimizedNote, 304, 22)]);

        _isSetUp = isSetUp;
        _page = isSetUp ? Page.Settings : Page.Check;
        _startup.Location = new(Edge, isSetUp ? 148 : 192);
        _startup.Checked = !isSetUp || Startup.IsEnabled;
        if (isSetUp) _startup.CheckedChanged += (_, _) => SaveStartup();
        _pages[isSetUp ? Page.Settings : Page.Finish].Controls.Add(_startup);

        _button.Click += (_, _) => _next();
        AcceptButton = _button;
        Controls.AddRange([_button, _progress, .. _pages.Values]);
        ResumeLayout(false);
        PerformLayout();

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
            _logo.Dispose();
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

        var page = !canWork ? Page.Check : conflict && _page != Page.Check ? Page.Touchpad : _page;
        foreach (var (key, panel) in _pages) panel.Visible = key == page;
        // Setting TopMost brings the window forward even when nothing changes, which would close the tray menu.
        if (TopMost && page != Page.Touchpad) TopMost = false;

        _touchpadStep = conflict || _touchpadStep && page != Page.Check;
        int skipped = _touchpadStep ? 0 : 1;
        _progress.Text = _isSetUp || !canWork ? "" : $"{(int)page + 1 - (page > Page.Touchpad ? skipped : 0)} of {4 - skipped}";

        (_button.Text, _next) = !canWork ? ("Exit SwipeHop", Application.Exit)
            : page == Page.Touchpad ? ("Open touchpad settings", OpenTouchpadSettings)
            : page == Page.Finish ? ("Done", Finish)
            : _isSetUp ? ("Back", () => GoTo(Page.Settings))
            : ("Next", (Action)(() => GoTo(page == Page.Check ? Page.Gestures : Page.Finish)));
        _button.Visible = page != Page.Settings;
        int width = TextRenderer.MeasureText(_button.Text, _button.Font).Width + LogicalToDeviceUnits(44);
        _button.SetBounds(ClientSize.Width - LogicalToDeviceUnits(Edge) - width, 0, width, 0, BoundsSpecified.X | BoundsSpecified.Width);
    }

    void GoTo(Page page)
    {
        _page = page;
        CheckDevice();
    }

    void OpenTouchpadSettings()
    {
        // Keeps the steps in sight beside the Settings app until the setting is changed.
        var area = Screen.FromControl(this).WorkingArea;
        Location = new(area.Right - Width - 16, area.Top + (area.Height - Height) / 2);
        TopMost = true;
        OpenWindowsSettings("devices-touchpad");
    }

    static void OpenWindowsSettings(string page) =>
        Process.Start(new ProcessStartInfo("ms-settings:" + page) { UseShellExecute = true })?.Dispose();

    void SaveStartup()
    {
        if (Startup.TrySet(_startup.Checked)) return;
        // It was turned off in Windows' startup list, and only the user can turn it back on, so open that list.
        _startup.Checked = false;
        OpenWindowsSettings("startupapps");
    }

    void Finish()
    {
        SaveStartup();
        Registry.SetValue(AppKey, "SetUp", 1);
        Close();
    }

    // The welcome page shows until the user has finished setup once.
    static bool IsSetUp => Registry.GetValue(AppKey, "SetUp", null) is 1;

    PictureBox Logo() => new() { Image = _logo, SizeMode = PictureBoxSizeMode.Zoom, Bounds = new(Edge, 24, 56, 56) };

    static Label Title(string text, int y)
    {
        var label = MakeLabel(new(Edge - 6, y, RowWidth + 6, 36), 17, Theme.Text, "Segoe UI Semibold");
        label.Text = text;
        return label;
    }

    static Label Note(string text, int y, int height)
    {
        var label = MakeLabel(new(Edge - 3, y, RowWidth + 3, height), 9.5f, Theme.Muted);
        label.Text = text;
        return label;
    }

    static Label MakeLabel(Rectangle bounds, float size, Color color, string font = "Segoe UI") => new()
    {
        Bounds = bounds,
        Font = new Font(font, size),
        ForeColor = color,
        UseMnemonic = false,
    };

    sealed class RoundedButton : Button
    {
        bool _hover;

        public RoundedButton()
        {
            Font = new Font("Segoe UI Semibold", 10);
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
            using var shape = Theme.Rounded(new(1, 1, Width - 3, Height - 3), 5 * scale);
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
