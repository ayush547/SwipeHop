using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SwipeHop;

/// <summary>The logo on a card the size of the settings window, which it fades into.</summary>
static class Splash
{
    const int TitleBar = 31;

    public static void Show(Action openWindow)
    {
        using var desktop = Graphics.FromHwnd(0);
        float scale = desktop.DpiX / 96;
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        var size = new Size((int)(SettingsWindow.DesignSize.Width * scale) + 2,
            (int)((SettingsWindow.DesignSize.Height + TitleBar) * scale));
        var bounds = new Rectangle(screen.X + (screen.Width - size.Width) / 2, screen.Y + (screen.Height - size.Height) / 2, size.Width, size.Height);
        using var image = Render(size, scale);
        new FadingOverlay().Show(image, bounds, 180, 650, 220, openWindow);
    }

    static Bitmap Render(Size size, float scale)
    {
        var image = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        using var graphics = Graphics.FromImage(image);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        using var card = Theme.Rounded(new(0.5f, 0.5f, size.Width - 1, size.Height - 1), 8 * scale);
        Theme.Fill(graphics, card, Theme.Back);
        using var border = new Pen(Color.FromArgb(90, 128, 128, 128));
        graphics.DrawPath(border, card);

        using var logo = SettingsWindow.LoadLogo();
        float side = 128 * scale;
        graphics.DrawImage(logo, (size.Width - side) / 2, (size.Height - side) / 2, side, side);
        return image;
    }
}
