using System.Runtime.InteropServices;

namespace SwipeHop;

static unsafe class Native
{
    public const int WM_INPUT = 0x00FF, WM_INPUT_DEVICE_CHANGE = 0x00FE, GIDC_REMOVAL = 2;
    public const uint RIDEV_INPUTSINK = 0x100, RIDEV_DEVNOTIFY = 0x2000, RID_INPUT = 0x10000003, RIM_TYPEHID = 2;
    public const uint RIDI_PREPARSEDDATA = 0x20000005, RIDI_DEVICEINFO = 0x2000000B;
    public const int HidP_Input = 0, HIDP_STATUS_SUCCESS = 0x00110000;
    public const uint GA_ROOTOWNER = 3, GW_OWNER = 4, INPUT_MOUSE = 0, INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 0x2, ULW_ALPHA = 0x2;
    public const byte AC_SRC_ALPHA = 1;
    public const int GWL_STYLE = -16, GWL_EXSTYLE = -20, DWMWA_EXTENDED_FRAME_BOUNDS = 9, DWMWA_CLOAKED = 14, DWMWA_CAPTION_COLOR = 35;
    public const long WS_MINIMIZEBOX = 0x20000;
    public const int ASFW_ANY = -1;
    public const long WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_LAYERED = 0x80000;
    public const uint WS_POPUP = 0x80000000, SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10, SWP_ASYNCWINDOWPOS = 0x4000, SWP_SHOWWINDOW = 0x40, SRCCOPY = 0x00CC0020;
    public const uint SPI_GETCLIENTAREAANIMATION = 0x1042;
    public const uint DWM_TNP_RECTDESTINATION = 0x1, DWM_TNP_OPACITY = 0x4, DWM_TNP_VISIBLE = 0x8;
    public const int WM_ERASEBKGND = 0x0014, SW_HIDE = 0;
    public const nint HWND_TOPMOST = -1, HWND_TOP = 0;

    [StructLayout(LayoutKind.Sequential)]
    public struct RAWINPUTDEVICE { public ushort UsagePage, Usage; public uint Flags; public nint Target; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RAWINPUTDEVICELIST { public nint Handle; public uint Type; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RAWINPUTHEADER { public uint Type, Size; public nint Device, WParam; }

    [StructLayout(LayoutKind.Explicit, Size = 64)]
    public struct HIDP_CAPS { [FieldOffset(48)] public ushort NumberInputValueCaps; }

    [StructLayout(LayoutKind.Explicit, Size = 72)]
    public struct HIDP_VALUE_CAPS
    {
        [FieldOffset(0)] public ushort UsagePage;
        [FieldOffset(6)] public ushort LinkCollection;
        [FieldOffset(40)] public int LogicalMin;
        [FieldOffset(44)] public int LogicalMax;
        [FieldOffset(48)] public int PhysicalMin;
        [FieldOffset(52)] public int PhysicalMax;
        [FieldOffset(56)] public ushort Usage;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT { public int X, Y; public uint Data, Flags, Time; public nint ExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort Key, Scan; public uint Flags, Time; public nint ExtraInfo; }

    // Offsets are for 64-bit Windows.
    [StructLayout(LayoutKind.Explicit)]
    public struct INPUT
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public MOUSEINPUT Mouse;
        [FieldOffset(8)] public KEYBDINPUT Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

    /// <summary>The focused app's main window, even while one of its dialogs has focus.</summary>
    public static nint FocusedWindow() => GetAncestor(GetForegroundWindow(), GA_ROOTOWNER);

    /// <summary>False if the user turned off animation effects in Windows.</summary>
    public static bool AnimationsEnabled()
    {
        int enabled = 1;
        SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION, 0, &enabled, 0);
        return enabled != 0;
    }

    public static string ClassName(nint window)
    {
        char* name = stackalloc char[256];
        return new string(name, 0, GetClassNameW(window, name, 256));
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct DWM_THUMBNAIL_PROPERTIES
    {
        public uint Flags;
        public RECT Destination, Source;
        public byte Opacity;
        public int Visible, SourceClientAreaOnly;
    }

    [DllImport("user32", SetLastError = true)] public static extern bool RegisterRawInputDevices(RAWINPUTDEVICE* devices, uint count, uint size);
    [DllImport("user32")] public static extern uint GetRawInputDeviceList(RAWINPUTDEVICELIST* devices, ref uint count, uint size);
    [DllImport("user32")] public static extern uint GetRawInputDeviceInfoW(nint device, uint command, void* data, ref uint size);
    [DllImport("user32")] public static extern uint GetRawInputData(nint input, uint command, void* data, ref uint size, uint headerSize);

    [DllImport("hid")] public static extern int HidP_GetCaps(nint preparsed, out HIDP_CAPS caps);
    [DllImport("hid")] public static extern int HidP_GetValueCaps(int type, HIDP_VALUE_CAPS* caps, ref ushort count, nint preparsed);
    [DllImport("hid")] public static extern int HidP_GetUsageValue(int type, ushort page, ushort collection, ushort usage, out uint value, nint preparsed, byte* report, uint length);
    [DllImport("hid")] public static extern int HidP_GetUsages(int type, ushort page, ushort collection, ushort* usages, ref uint count, nint preparsed, byte* report, uint length);

    [DllImport("user32")] public static extern bool EnumWindows(delegate* unmanaged<nint, nint, int> callback, nint data);
    [DllImport("user32")] public static extern bool IsWindow(nint window);
    [DllImport("user32")] public static extern bool IsWindowVisible(nint window);
    [DllImport("user32")] public static extern bool IsIconic(nint window);
    [DllImport("user32")] public static extern int GetWindowTextLengthW(nint window);
    [DllImport("user32")] public static extern nint GetShellWindow();
    [DllImport("user32")] public static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32")] public static extern nint GetWindow(nint window, uint command);
    [DllImport("user32")] public static extern nint GetAncestor(nint window, uint flags);
    [DllImport("user32")] public static extern nint GetForegroundWindow();
    [DllImport("user32")] public static extern uint GetMessagePos();
    [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] public static extern int GetMessageTime();
    [DllImport("user32")] public static extern bool SetForegroundWindow(nint window);
    [DllImport("user32")] public static extern bool AllowSetForegroundWindow(int processId);
    [DllImport("user32")] public static extern nint GetLastActivePopup(nint window);
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(nint window, out uint processId);
    [DllImport("user32")] public static extern uint SendInput(uint count, INPUT* inputs, int size);
    [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);
    [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
    [DllImport("dwmapi")] public static extern int DwmRegisterThumbnail(nint destination, nint source, out nint thumbnail);
    [DllImport("dwmapi")] public static extern int DwmUnregisterThumbnail(nint thumbnail);
    [DllImport("dwmapi")] public static extern int DwmUpdateThumbnailProperties(nint thumbnail, DWM_THUMBNAIL_PROPERTIES* properties);
    [DllImport("dwmapi")] public static extern int DwmFlush();
    [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(nint window, int attribute, out RECT value, int size);

    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassNameW(nint window, char* name, int length);
    [DllImport("dwmapi")] public static extern int DwmGetColorizationColor(out uint color, out bool opaque);
    [DllImport("user32")] public static extern bool UpdateLayeredWindow(nint window, nint screen, Point* position, Size* size, nint source, Point* origin, uint key, BLENDFUNCTION* blend, uint flags);
    [DllImport("user32")] public static extern bool IsZoomed(nint window);
    [DllImport("user32")] public static extern bool GetWindowRect(nint window, out RECT rect);
    [DllImport("user32")] public static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32")] public static extern bool ShowWindow(nint window, int command);
    [DllImport("user32")] public static extern bool UpdateWindow(nint window);
    [DllImport("user32")] public static extern bool SystemParametersInfoW(uint action, uint param, void* data, uint flags);
    [DllImport("user32")] public static extern nint GetDC(nint window);
    [DllImport("user32")] public static extern int ReleaseDC(nint window, nint dc);
    [DllImport("gdi32")] public static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] public static extern nint CreateCompatibleBitmap(nint dc, int width, int height);
    [DllImport("gdi32")] public static extern nint SelectObject(nint dc, nint item);
    [DllImport("gdi32")] public static extern bool BitBlt(nint target, int x, int y, int width, int height, nint source, int sourceX, int sourceY, uint operation);
    [DllImport("gdi32")] public static extern bool DeleteDC(nint dc);
    [DllImport("gdi32")] public static extern bool DeleteObject(nint item);
}
