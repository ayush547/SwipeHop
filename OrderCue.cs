using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SwipeHop;

/// <summary>A row of dots, one per window, showing the place a window was moved to.</summary>
sealed class OrderCue : FadingOverlay
{
    public void Show(nint window, int place, int count)
    {
        var area = Screen.FromHandle(window).WorkingArea;
        using var image = Render(area.Height / 80f, place, count);
        var corner = new Point(area.X + (area.Width - image.Width) / 2, area.Bottom - image.Height * 3);
        Show(image, new Rectangle(corner, image.Size), 0, 700, 250);
    }

    // The moved window's dot is three times as wide as the others.
    static Bitmap Render(float dot, int place, int count)
    {
        var size = new SizeF(dot * (2 * count + 5), dot * 3.4f);
        var bitmap = new Bitmap((int)size.Width, (int)size.Height, PixelFormat.Format32bppPArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new RectangleF(0.5f, 0.5f, bitmap.Width - 1, bitmap.Height - 1);
        Theme.FillBox(graphics, card, Theme.Back, 0.95f, card.Height / 2 - 1);
        using (var outline = Theme.Rounded(card, card.Height / 2 - 1))
        using (var border = new Pen(Color.FromArgb(90, 128, 128, 128)))
            graphics.DrawPath(border, outline);

        float x = dot * 2;
        for (int i = 0; i < count; i++)
        {
            bool moved = i == place;
            var bounds = new RectangleF(x, (bitmap.Height - dot) / 2, moved ? dot * 3 : dot, dot);
            Theme.FillBox(graphics, bounds, moved ? Theme.Finger : Theme.Muted, moved ? 1 : 0.6f, dot / 2 - 0.1f);
            x += bounds.Width + dot;
        }
        return bitmap;
    }
}
