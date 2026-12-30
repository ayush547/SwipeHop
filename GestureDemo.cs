using System.Diagnostics;
using System.Drawing.Drawing2D;
using static SwipeHop.Theme;

namespace SwipeHop;

/// <summary>A looping picture of each swipe and what it does. Clicking a caption repeats only that one. Drawn at 360 x 280 and scaled to the control.</summary>
sealed class GestureDemo : Control
{
    const double StepMs = 2400;

    static readonly RectangleF Display = new(75, 2, 210, 118), Pad = new(127, 134, 106, 58), ShiftKey = new(61, 148, 52, 30);
    static readonly Color
        AppA = Color.FromArgb(74, 144, 226), AppB = Color.FromArgb(108, 120, 138), AppC = Color.FromArgb(152, 162, 178);
    static readonly RectangleF[] CaptionBoxes = [new(0, 206, 176, 33), new(183, 206, 176, 33), new(0, 246, 176, 33), new(183, 246, 176, 33)];
    static readonly (string Arrow, string Text)[] Captions =
        [("\u2190  \u2192", "Switch apps"), ("\u2191", "All windows"), ("\u2193", "Desktop"), ("\u2190  \u2192", "Reorder")];

    readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    readonly Stopwatch _clock = Stopwatch.StartNew();
    int? _picked;

    public GestureDemo()
    {
        DoubleBuffered = true;
        AccessibleRole = AccessibleRole.Graphic;
        AccessibleName = "Swipe left or right to switch apps, up to see all windows, down to show the desktop. Hold Shift and swipe left or right to reorder apps.";
        _timer.Tick += (_, _) => Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        _timer.Enabled = Visible;
        if (Visible) _clock.Restart();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = CaptionAt(e.Location) is null ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || CaptionAt(e.Location) is not { } caption) return;
        _picked = caption;
        _clock.Restart();
    }

    int? CaptionAt(Point p) => Array.FindIndex(CaptionBoxes, box => box.Contains(p.X * 360f / Width, p.Y * 280f / Height)) is >= 0 and var i ? i : null;

    protected override void OnPaint(PaintEventArgs e) => Draw(e.Graphics, _clock.Elapsed.TotalMilliseconds);

    void Draw(Graphics g, double time)
    {
        int turn = (int)(time / StepMs);
        // Left and right take a step each: 0 and 1 switch apps, 4 and 5 reorder them.
        int step = _picked switch { null => turn % 6, 0 => turn % 2, 3 => 4 + turn % 2, int caption => caption + 1 };
        double t = time % StepMs;
        float swipe = Ease((t - 350) / 550);
        float shown = swipe * (1 - Ease((t - 1950) / 350)); // Up and down return by themselves before the next step.

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(Width / 360f, Height / 280f);
        using (var display = Theme.Rounded(Display, 9))
        {
            var state = g.Save();
            g.SetClip(display);
            Fill(g, display, Theme.Card);
            FillBox(g, Display, Theme.Accent, 0.25f, 9); // The desktop.
            DrawApps(g, step, swipe, shown);
            g.Restore(state);
            using var frame = new Pen(Theme.Muted, 1.5f);
            g.DrawPath(frame, display);
        }

        using (var pad = Theme.Rounded(Pad, 8))
        {
            Fill(g, pad, Theme.Card);
            using var outline = new Pen(Theme.Muted, 1.2f);
            g.DrawPath(outline, pad);
        }
        if (step >= 4) DrawShiftKey(g);
        DrawFingers(g, step, swipe, Math.Min(Ease(t / 250), 1 - Ease((t - 1000) / 300)));
        DrawCaptions(g, step switch { 0 or 1 => 0, 2 => 1, 3 => 2, _ => 3 });
    }

    static void DrawApps(Graphics g, int step, float swipe, float shown)
    {
        if (step < 2)
        {
            float offset = (step == 0 ? swipe : 1 - swipe) * Display.Width;
            DrawApp(g, Shift(Display, -offset, 0), AppA, 1);
            DrawApp(g, Shift(Display, Display.Width - offset, 0), AppB, 1);
        }
        else if (step == 2)
        {
            DrawApp(g, Tile(1), AppB, shown);
            DrawApp(g, Tile(2), AppC, shown);
            DrawApp(g, Blend(Display, Tile(0), shown), AppA, 1);
        }
        else if (step == 3) DrawApp(g, Shift(Display, 0, shown * Display.Height), AppA, 1 - shown);
        else
        {
            float moved = step == 4 ? swipe : 1 - swipe;
            DrawApp(g, Blend(Tile(0), Tile(1), moved), AppB, 1);
            DrawApp(g, Tile(2), AppC, 1);
            DrawApp(g, Blend(Tile(1), Tile(0), moved), AppA, 1);
        }
    }

    static void DrawApp(Graphics g, RectangleF r, Color color, float opacity)
    {
        float u = r.Width / 210;
        FillBox(g, r, color, opacity, 5 * u);
        FillBox(g, new(r.X, r.Y, r.Width, 15 * u), Color.Black, opacity * 0.16f, 5 * u);
        FillBox(g, new(r.X + 16 * u, r.Y + 32 * u, 60 * u, 66 * u), Color.White, opacity * 0.55f, 5 * u);
        FillBox(g, new(r.X + 90 * u, r.Y + 34 * u, 100 * u, 10 * u), Color.White, opacity * 0.8f, 4 * u);
        FillBox(g, new(r.X + 90 * u, r.Y + 54 * u, 78 * u, 8 * u), Color.White, opacity * 0.5f, 3 * u);
        FillBox(g, new(r.X + 90 * u, r.Y + 70 * u, 88 * u, 8 * u), Color.White, opacity * 0.5f, 3 * u);
    }

    static void DrawShiftKey(Graphics g)
    {
        FillBox(g, ShiftKey, Theme.Accent, 1, 6);
        using var font = new Font("Segoe UI Semibold", 13, GraphicsUnit.Pixel);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("Shift", font, Brushes.White, ShiftKey, center);
    }

    static void DrawFingers(Graphics g, int step, float swipe, float opacity)
    {
        float travel = swipe * 2 - 1;
        var (dx, dy) = step switch { 0 or 4 => (-travel * 16, 0f), 1 or 5 => (travel * 16, 0f), 2 => (0f, -travel * 12), _ => (0f, travel * 12) };
        using var brush = new SolidBrush(Color.FromArgb((int)(255 * opacity), Theme.Finger));
        for (int i = -1; i <= 1; i++)
            g.FillEllipse(brush, Pad.X + Pad.Width / 2 + i * 19 + dx - 6, Pad.Y + Pad.Height / 2 + (i == 0 ? -4 : 2) + dy - 6, 12, 12);
    }

    static void DrawCaptions(Graphics g, int active)
    {
        using var arrows = new Font("Segoe UI Semibold", 17, GraphicsUnit.Pixel);
        using var words = new Font("Segoe UI", 13, GraphicsUnit.Pixel);
        using var left = new StringFormat { LineAlignment = StringAlignment.Center };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        for (int i = 0; i < Captions.Length; i++)
        {
            var box = CaptionBoxes[i];
            FillBox(g, box, Theme.Card, 1, 5);
            if (i == active) FillBox(g, box, Theme.Accent, 0.3f, 5);
            using var brush = new SolidBrush(i == active ? Theme.Text : Theme.Muted);
            var text = RectangleF.Inflate(box, -9, 0);
            g.DrawString(Captions[i].Text, words, brush, text, left);
            g.DrawString(Captions[i].Arrow, arrows, brush, Shift(text, 0, -2), right);
            if (i == 3) g.DrawString("Shift", words, brush, Shift(text, -46, 0), right);
        }
    }

    static RectangleF Tile(int i) => new(Display.X + 11 + i * 65, Display.Y + 42, 58, 58 * Display.Height / Display.Width);

    static RectangleF Shift(RectangleF r, float x, float y) => new(r.X + x, r.Y + y, r.Width, r.Height);

    static RectangleF Blend(RectangleF a, RectangleF b, float t) =>
        new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Width + (b.Width - a.Width) * t, a.Height + (b.Height - a.Height) * t);

    static float Ease(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return (float)(t * t * (3 - 2 * t));
    }
}
