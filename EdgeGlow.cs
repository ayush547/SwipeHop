using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using static SwipeHop.Native;

namespace SwipeHop;

enum Edge { Left, Right, Top, Bottom }

/// <summary>A soft glow on the edge new content would have come from, when a swipe has nowhere to go.</summary>
sealed class EdgeGlow : FadingOverlay
{
    const double DepthRatio = 0.03;

    public void Show(nint window, Edge edge)
    {
        var area = Screen.FromHandle(window).Bounds;
        int depth = (int)(area.Width * DepthRatio);
        var bounds = edge switch
        {
            Edge.Left => area with { Width = depth },
            Edge.Right => area with { X = area.Right - depth, Width = depth },
            Edge.Top => area with { Height = depth },
            _ => area with { Y = area.Bottom - depth, Height = depth },
        };

        using var image = Render(bounds.Size, edge);
        Show(image, bounds, 80, 0, 320);
    }

    static Bitmap Render(Size size, Edge edge)
    {
        // Centred on the screen edge, so only the inner half of the ellipse is seen.
        var (center, radius) = edge switch
        {
            Edge.Left => (new PointF(0, size.Height / 2f), new SizeF(size.Width, size.Height / 2f)),
            Edge.Right => (new PointF(size.Width, size.Height / 2f), new SizeF(size.Width, size.Height / 2f)),
            Edge.Top => (new PointF(size.Width / 2f, 0), new SizeF(size.Width / 2f, size.Height)),
            _ => (new PointF(size.Width / 2f, size.Height), new SizeF(size.Width / 2f, size.Height)),
        };
        var color = VisibleAccent();
        var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        using var graphics = Graphics.FromImage(bitmap);
        using var path = new GraphicsPath();
        path.AddEllipse(center.X - radius.Width, center.Y - radius.Height, radius.Width * 2, radius.Height * 2);
        using var brush = new PathGradientBrush(path)
        {
            CenterPoint = center,
            CenterColor = color,
            SurroundColors = [Color.FromArgb(0, color)],
        };
        graphics.FillPath(brush, path);
        return bitmap;
    }

    // Accent colors can be too dark or gray to show up against dark or light apps.
    static Color VisibleAccent()
    {
        DwmGetColorizationColor(out uint argb, out _);
        var accent = Color.FromArgb((int)argb);
        if (accent.GetSaturation() < 0.2) return Color.DodgerBlue;
        double gain = 255.0 / Math.Max(accent.R, Math.Max(accent.G, accent.B));
        return Color.FromArgb((int)(accent.R * gain), (int)(accent.G * gain), (int)(accent.B * gain));
    }
}
