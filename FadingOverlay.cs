using System.Diagnostics;
using static SwipeHop.Native;

namespace SwipeHop;

/// <summary>Fades a picture in and out above everything, without taking focus or clicks.</summary>
class FadingOverlay : NativeWindow
{
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 10 };
    readonly Stopwatch _clock = new();
    double _fadeInMs, _holdMs, _fadeOutMs;
    Rectangle _bounds;
    nint _bitmap;
    Action? _beforeFadeOut;

    public FadingOverlay()
    {
        CreateHandle(new CreateParams
        {
            Style = unchecked((int)WS_POPUP),
            ExStyle = (int)(WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE),
        });
        _timer.Tick += (_, _) => Step();
    }

    /// <param name="image">Premultiplied, and the size of <paramref name="bounds"/>.</param>
    public void Show(Bitmap image, Rectangle bounds, double fadeInMs, double holdMs, double fadeOutMs, Action? beforeFadeOut = null)
    {
        (_bounds, _fadeInMs, _holdMs, _fadeOutMs, _beforeFadeOut) = (bounds, fadeInMs, holdMs, fadeOutMs, beforeFadeOut);
        if (_bitmap != 0) DeleteObject(_bitmap);
        _bitmap = image.GetHbitmap(Color.FromArgb(0));
        _clock.Restart();
        Step();
        SetWindowPos(Handle, HWND_TOPMOST, bounds.X, bounds.Y, bounds.Width, bounds.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        _timer.Start();
    }

    void Step()
    {
        double t = _clock.Elapsed.TotalMilliseconds, fadeOutAt = _fadeInMs + _holdMs;
        if (t >= fadeOutAt && _beforeFadeOut is { } action)
        {
            _beforeFadeOut = null;
            _timer.Stop();
            try { action(); }
            finally
            {
                // The action may take a while, such as opening a window, so start the fade only now.
                (_fadeInMs, _holdMs, t, fadeOutAt) = (0, 0, 0, 0);
                _clock.Restart();
                _timer.Start();
            }
        }
        if (t >= fadeOutAt + _fadeOutMs)
        {
            _timer.Stop();
            ShowWindow(Handle, SW_HIDE);
            DeleteObject(_bitmap);
            _bitmap = 0;
            return;
        }
        double level = t < _fadeInMs ? t / _fadeInMs : t < fadeOutAt ? 1 : 1 - (t - fadeOutAt) / _fadeOutMs;
        Present((byte)(255 * level));
    }

    unsafe void Present(byte opacity)
    {
        nint memory = CreateCompatibleDC(0);
        nint previous = SelectObject(memory, _bitmap);
        Point position = _bounds.Location, origin = default;
        Size size = _bounds.Size;
        var blend = new BLENDFUNCTION { SourceConstantAlpha = opacity, AlphaFormat = AC_SRC_ALPHA };
        UpdateLayeredWindow(Handle, 0, &position, &size, memory, &origin, 0, &blend, ULW_ALPHA);
        SelectObject(memory, previous);
        DeleteDC(memory);
    }
}
