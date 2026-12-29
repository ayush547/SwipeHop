using static SwipeHop.Native;

namespace SwipeHop;

/// <summary>Task View and show desktop, always through Windows' own shortcuts.</summary>
sealed class ShellGestures(EdgeGlow glow)
{
    const ushort VK_LWIN = 0x5B, VK_TAB = 0x09, VK_D = 0x44;

    bool _leftForDesktop;

    public void Up()
    {
        // Only after our own swipe down, so that up still opens Task View on an empty desktop.
        if (_leftForDesktop && RestoreFromDesktop()) return;
        bool inTaskView = IsTaskView(ClassName(GetForegroundWindow()));
        if (inTaskView) glow.Show(GetForegroundWindow(), Edge.Bottom);
        else PressWinAnd(VK_TAB);
        Log.Write(inTaskView ? "up: already in Task View" : "up: open Task View");
    }

    public void Down()
    {
        if (IsTaskView(ClassName(GetForegroundWindow())))
        {
            PressWinAnd(VK_TAB);
            Log.Write("down: close Task View");
        }
        else if (IsDesktopShown())
        {
            glow.Show(GetForegroundWindow(), Edge.Top);
            Log.Write("down: already on the desktop");
        }
        else
        {
            PressWinAnd(VK_D);
            _leftForDesktop = true;
            Log.Write("down: show desktop");
        }
    }

    /// <summary>Brings back the windows that "show desktop" minimized.</summary>
    /// <returns>False if the desktop isn't showing.</returns>
    public bool RestoreFromDesktop()
    {
        if (!IsDesktopShown()) return false;
        PressWinAnd(VK_D);
        _leftForDesktop = false;
        Log.Write("restored from desktop");
        KeepFocusedOnTop();
        return true;
    }

    // Windows returns focus to the right window, then stacks the others above it while they reappear.
    static async void KeepFocusedOnTop()
    {
        for (long end = Environment.TickCount64 + 800; Environment.TickCount64 < end; await Task.Delay(15))
        {
            nint focused = FocusedWindow();
            if (WindowSwitcher.OpenWindows().IndexOf(focused) > 0)
                SetWindowPos(focused, HWND_TOP, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS);
        }
    }

    static bool IsTaskView(string className) => className == "XamlExplorerHostIslandWindow";

    // The desktop also has focus after a click on it, so check that nothing is open too.
    // "Show desktop" can't minimize windows without a minimize button, such as dialogs, so those don't count.
    static bool IsDesktopShown() =>
        ClassName(GetForegroundWindow()) is "WorkerW" or "Progman"
        && !WindowSwitcher.OpenWindows().Exists(w => (GetWindowLongPtrW(w, GWL_STYLE) & WS_MINIMIZEBOX) != 0);

    static unsafe void PressWinAnd(ushort key)
    {
        INPUT* inputs = stackalloc INPUT[4];
        inputs[0] = Key(VK_LWIN, 0);
        inputs[1] = Key(key, 0);
        inputs[2] = Key(key, KEYEVENTF_KEYUP);
        inputs[3] = Key(VK_LWIN, KEYEVENTF_KEYUP);
        SendInput(4, inputs, sizeof(INPUT));
    }

    static INPUT Key(ushort key, uint flags) =>
        new() { Type = INPUT_KEYBOARD, Keyboard = new KEYBDINPUT { Key = key, Flags = flags } };
}
