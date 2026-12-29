using System.Diagnostics;
using System.Runtime.InteropServices;
using static SwipeHop.Native;

namespace SwipeHop;

/// <summary>Steps through the open windows on the cursor's display in a fixed order: oldest on the left, newest on the right.</summary>
sealed class WindowSwitcher(EdgeGlow glow)
{
    // Minimized windows and those on other desktops stay here so they keep their place.
    readonly List<nint> _order = [.. OpenWindows().AsEnumerable().Reverse()];
    readonly Transition _transition = new();
    readonly OrderCue _cue = new();
    int _switches;

    public async void Switch(int step)
    {
        var (open, current, front) = OnCursorDisplay();
        if (open.Count == 0) return;

        string cameFrom = ClassName(GetForegroundWindow());
        // Nothing switchable has focus, such as the desktop: return to the last used window.
        int next = current < 0 ? front : current + step;
        string direction = step > 0 ? "next" : "previous";
        if (next < 0 || next >= open.Count)
        {
            glow.Show(open[current], step > 0 ? Edge.Right : Edge.Left);
            Log.Write($"{direction}: at the end ({current + 1}/{open.Count})");
            return;
        }

        nint target = open[next];
        // The last used window is already in view, so there is nothing to animate.
        if (current < 0) Activate(target);
        else _transition.Run(open[current], target, step, () => Activate(target));

        int id = ++_switches;
        await Task.Delay(150);
        if (id != _switches) return;
        bool ok = FocusedWindow() == target;
        Log.Write($"{direction}: {current + 1} -> {next + 1}/{open.Count} {(ok ? "ok" : $"FAILED on {ProcessName(target)}, from {cameFrom} to {ClassName(GetForegroundWindow())}")}");
    }

    /// <summary>Moves the current window one place in the order.</summary>
    public void Move(int step)
    {
        var (open, current, _) = OnCursorDisplay();
        if (current < 0) return;

        int next = current + step;
        if (next < 0 || next >= open.Count)
        {
            glow.Show(open[current], step > 0 ? Edge.Right : Edge.Left);
            Log.Write($"move: at the end ({current + 1}/{open.Count})");
            return;
        }

        int a = _order.IndexOf(open[current]), b = _order.IndexOf(open[next]);
        (_order[a], _order[b]) = (_order[b], _order[a]);
        _cue.Show(open[current], next, open.Count);
        Log.Write($"move: {current + 1} -> {next + 1}/{open.Count}");
    }

    /// <returns>Open windows in order, with the places of the current one (-1 if none) and the front one.</returns>
    (List<nint> Open, int Current, int Front) OnCursorDisplay()
    {
        var all = Refresh();
        // Where the cursor was at the swipe: it may have moved on if the swipe waited for an animation.
        uint position = GetMessagePos();
        var display = Screen.FromPoint(new Point((short)position, (short)(position >> 16)));
        var topDown = all.FindAll(w => Screen.FromHandle(w).Equals(display));
        if (topDown.Count == 0) return ([], -1, -1);

        var open = _order.Where(topDown.Contains).ToList();
        nint current = FocusedWindow();
        // Focus is on another display: start from the front window on this one.
        if (all.Contains(current) && !topDown.Contains(current)) current = topDown[0];
        return (open, open.IndexOf(current), open.IndexOf(topDown[0]));
    }

    List<nint> Refresh()
    {
        var topDown = OpenWindows();
        _order.RemoveAll(w => !IsWindow(w));
        _order.AddRange(topDown.AsEnumerable().Reverse().Except(_order).ToList());
        return topDown;
    }

    /// <returns>Windows that can be switched to now, topmost first.</returns>
    public static unsafe List<nint> OpenWindows()
    {
        var topDown = new List<nint>();
        var handle = GCHandle.Alloc(topDown);
        try { EnumWindows(&Collect, GCHandle.ToIntPtr(handle)); }
        finally { handle.Free(); }
        return topDown;
    }

    [UnmanagedCallersOnly]
    static int Collect(nint window, nint list)
    {
        if (IsSwitchable(window)) ((List<nint>)GCHandle.FromIntPtr(list).Target!).Add(window);
        return 1;
    }

    static bool IsSwitchable(nint window)
    {
        if (!IsWindowVisible(window) || IsIconic(window) || GetWindowTextLengthW(window) == 0) return false;
        if (window == GetShellWindow()) return false;

        long style = GetWindowLongPtrW(window, GWL_EXSTYLE);
        if ((style & WS_EX_APPWINDOW) == 0
            && ((style & (WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) != 0 || GetWindow(window, GW_OWNER) != 0))
            return false;

        // Windows on other virtual desktops and suspended Store apps are "visible" but cloaked.
        return DwmGetWindowAttribute(window, DWMWA_CLOAKED, out int cloaked, sizeof(int)) != 0 || cloaked == 0;
    }

    public static unsafe void Activate(nint window)
    {
        // Windows only lets the process behind the latest input take focus; an empty mouse event qualifies us.
        var input = new INPUT { Type = INPUT_MOUSE };
        SendInput(1, &input, sizeof(INPUT));
        // An open dialog must get the focus instead of the window it blocks.
        SetForegroundWindow(GetLastActivePopup(window));
    }

    static string ProcessName(nint window)
    {
        GetWindowThreadProcessId(window, out uint pid);
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return process.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return "?"; }
    }
}
