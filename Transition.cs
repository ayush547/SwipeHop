using System.Diagnostics;
using System.Runtime.InteropServices;
using static SwipeHop.Native;

namespace SwipeHop;

/// <summary>Covers a window switch with a short animation drawn from live window previews.</summary>
sealed unsafe class Transition : NativeWindow
{
    const double SlideMs = 220, EnterMs = 160;
    const double EnterOffset = 0.04;

    nint _backdrop;

    public Transition() => CreateHandle(new CreateParams
    {
        Style = unchecked((int)WS_POPUP),
        ExStyle = (int)(WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE),
    });

    /// <summary>Calls <paramref name="activate"/> once the real windows are hidden behind the animation.</summary>
    // shortcut: blocks the UI thread, so a swipe made mid-animation waits for it to end; move to its own thread if that is felt.
    public void Run(nint from, nint to, int step, Action activate)
    {
        if (!AnimationsEnabled())
        {
            activate();
            return;
        }

        var screen = Screen.FromHandle(to);
        bool sameScreen = Screen.FromHandle(from).Equals(screen);
        bool slide = sameScreen && IsZoomed(from) && IsZoomed(to);
        // The target already shows behind a smaller window, so only that window moves.
        bool reveal = sameScreen && !IsZoomed(from)
            && WindowSwitcher.OpenWindows().Find(w => IsZoomed(w) && Screen.FromHandle(w).Equals(screen)) == to;
        // Between two smaller windows the target may be partly in view, and moving it would show it twice.
        double enterOffset = IsZoomed(from) || IsZoomed(to) ? EnterOffset : 0;
        var area = slide || reveal ? screen.WorkingArea : screen.Bounds;

        nint fromPreview = 0, toPreview = 0;
        bool activated = false;
        try
        {
            // Later previews are drawn on top.
            if (DwmRegisterThumbnail(Handle, to, out toPreview) != 0) return;
            if ((slide || reveal) && DwmRegisterThumbnail(Handle, from, out fromPreview) != 0) return;
            if (!slide && !reveal) CaptureBackdrop(area);

            void Draw(double progress)
            {
                double eased = 1 - Math.Pow(1 - progress, 3);
                if (slide)
                {
                    int shift = (int)Math.Round(area.Width * eased);
                    Place(fromPreview, from, area, -step * shift, 255);
                    Place(toPreview, to, area, step * (area.Width - shift), 255);
                }
                else if (reveal)
                {
                    int shift = (int)Math.Round(area.Width * EnterOffset * eased);
                    Place(toPreview, to, area, 0, 255);
                    Place(fromPreview, from, area, -step * shift, (byte)(255 * (1 - eased)));
                }
                else
                {
                    int shift = (int)Math.Round(area.Width * enterOffset * (1 - eased));
                    Place(toPreview, to, area, step * shift, (byte)(255 * eased));
                }
            }

            Draw(0);
            SetWindowPos(Handle, HWND_TOPMOST, area.X, area.Y, area.Width, area.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
            UpdateWindow(Handle);
            DwmFlush();
            activate();
            activated = true;

            double duration = slide ? SlideMs : EnterMs, elapsed = 0, worst = 0;
            int frames = 0;
            var clock = Stopwatch.StartNew();
            while (elapsed < duration)
            {
                Draw(elapsed / duration);
                DwmFlush();
                double now = clock.Elapsed.TotalMilliseconds;
                worst = Math.Max(worst, now - elapsed);
                elapsed = now;
                frames++;
            }
            Draw(1);
            DwmFlush();
            Log.Write($"{(slide ? "slide" : reveal ? "reveal" : "enter")}: {frames} frames in {elapsed:0} ms, slowest {worst:0.0} ms");
        }
        finally
        {
            if (!activated) activate();
            ShowWindow(Handle, SW_HIDE);
            if (fromPreview != 0) DwmUnregisterThumbnail(fromPreview);
            if (toPreview != 0) DwmUnregisterThumbnail(toPreview);
            if (_backdrop != 0) DeleteObject(_backdrop);
            _backdrop = 0;
        }
    }

    static void Place(nint preview, nint window, Rectangle area, int shift, byte opacity)
    {
        // Previews exclude the invisible resize borders that GetWindowRect includes.
        DwmGetWindowAttribute(window, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT r, sizeof(RECT));
        var properties = new DWM_THUMBNAIL_PROPERTIES
        {
            Flags = DWM_TNP_RECTDESTINATION | DWM_TNP_OPACITY | DWM_TNP_VISIBLE,
            Destination = new RECT
            {
                Left = r.Left - area.X + shift,
                Top = r.Top - area.Y,
                Right = r.Right - area.X + shift,
                Bottom = r.Bottom - area.Y,
            },
            Opacity = opacity,
            Visible = 1,
        };
        DwmUpdateThumbnailProperties(preview, &properties);
    }

    void CaptureBackdrop(Rectangle area)
    {
        nint screen = GetDC(0), memory = CreateCompatibleDC(screen);
        _backdrop = CreateCompatibleBitmap(screen, area.Width, area.Height);
        nint previous = SelectObject(memory, _backdrop);
        BitBlt(memory, 0, 0, area.Width, area.Height, screen, area.X, area.Y, SRCCOPY);
        SelectObject(memory, previous);
        DeleteDC(memory);
        ReleaseDC(0, screen);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_ERASEBKGND)
        {
            if (_backdrop != 0)
            {
                nint memory = CreateCompatibleDC(m.WParam);
                nint previous = SelectObject(memory, _backdrop);
                GetWindowRect(Handle, out var r);
                BitBlt(m.WParam, 0, 0, r.Right - r.Left, r.Bottom - r.Top, memory, 0, 0, SRCCOPY);
                SelectObject(memory, previous);
                DeleteDC(memory);
            }
            m.Result = 1;
            return;
        }
        base.WndProc(ref m);
    }

    static bool AnimationsEnabled()
    {
        int enabled = 1;
        SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION, 0, &enabled, 0);
        return enabled != 0;
    }
}
