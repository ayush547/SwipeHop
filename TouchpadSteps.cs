using System.Drawing.Drawing2D;
using static SwipeHop.Theme;

namespace SwipeHop;

/// <summary>Numbered steps for turning off Windows' own swipes, with a picture of each setting. Drawn at 360 x 262.</summary>
sealed class TouchpadSteps : Control
{
    public TouchpadSteps()
    {
        DoubleBuffered = true;
        AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = "1. Open touchpad settings with the button below. 2. Click Three-finger gestures. 3. Set Swipes to Nothing.";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(Width / 360f, Height / 262f);
        FillBox(g, new(0, 0, 359, 261), Card, 1, 14);

        using var words = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
        using var strong = new Font("Segoe UI Semibold", 14, GraphicsUnit.Pixel);
        using var icons = new Font("Segoe MDL2 Assets", 11, GraphicsUnit.Pixel);
        using var text = new SolidBrush(Theme.Text);

        DrawStep(g, 1, 18, "Click the button below", strong, text);

        DrawStep(g, 2, 62, "Click \"Three-finger gestures\"", strong, text);
        FillBox(g, new(52, 94, 290, 40), Back, 1, 6);
        g.DrawString("Three-finger gestures", words, text, 64, 104);
        g.DrawString("\uE70D", icons, text, 316, 109);

        DrawStep(g, 3, 152, "Set \"Swipes\" to \"Nothing\"", strong, text);
        FillBox(g, new(52, 184, 290, 58), Back, 1, 6);
        g.DrawString("Swipes", words, text, 64, 203);
        using var choice = Rounded(new(196, 196, 134, 34), 5);
        Fill(g, choice, Card);
        using var ring = new Pen(Finger, 2);
        g.DrawPath(ring, choice);
        g.DrawString("Nothing", strong, text, 206, 203);
        g.DrawString("\uE70D", icons, text, 308, 208);
    }

    static void DrawStep(Graphics g, int number, float y, string text, Font font, Brush brush)
    {
        using var circle = new SolidBrush(Accent);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.FillEllipse(circle, 16, y, 24, 24);
        g.DrawString($"{number}", font, Brushes.White, new RectangleF(16, y, 25, 25), center);
        g.DrawString(text, font, brush, 50, y + 2);
    }
}
