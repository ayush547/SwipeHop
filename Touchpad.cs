using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using static SwipeHop.Native;

namespace SwipeHop;

/// <summary>A finger on the touchpad. Both axes are fractions of the touchpad's width.</summary>
readonly record struct Contact(int Id, double X, double Y);

/// <summary>Reads precision touchpad reports through Raw Input, including while in the background.</summary>
sealed unsafe class Touchpad : NativeWindow
{
    const ushort PageGeneric = 0x01, PageDigitizer = 0x0D;
    const ushort UsageTouchpad = 0x05, UsageX = 0x30, UsageY = 0x31;
    const ushort UsageTip = 0x42, UsageContactId = 0x51, UsageContactCount = 0x54;

    readonly record struct Axis(int Min, int Max, double Physical);
    readonly record struct Slot(ushort Collection, Axis X, Axis Y);
    sealed record Device(nint Preparsed, Slot[] Slots);

    readonly Dictionary<nint, Device?> _devices = [];
    readonly List<Contact> _frame = [];
    byte[] _buffer = [];
    int _pending;

    public event Action<IReadOnlyList<Contact>>? Frame;

    /// <returns>False if no precision touchpad is connected.</returns>
    public bool Start()
    {
        CreateHandle(new CreateParams());
        var registration = new RAWINPUTDEVICE
        {
            UsagePage = PageDigitizer,
            Usage = UsageTouchpad,
            Flags = RIDEV_INPUTSINK | RIDEV_DEVNOTIFY,
            Target = Handle,
        };
        if (!RegisterRawInputDevices(&registration, 1, (uint)sizeof(RAWINPUTDEVICE)))
            throw new Win32Exception();

        bool found = IsConnected();
        Log.Write($"started, precision touchpad found: {found}");
        return found;
    }

    // Undocumented; this is what the "Three-finger gestures" dropdown in Settings writes, with 0 meaning "Nothing".
    public static bool WindowsHandlesSwipes() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\PrecisionTouchPad",
            "ThreeFingerSlideEnabled", null) is not 0;

    public static bool IsConnected()
    {
        uint count = 0;
        GetRawInputDeviceList(null, ref count, (uint)sizeof(RAWINPUTDEVICELIST));
        var devices = new RAWINPUTDEVICELIST[count];
        fixed (RAWINPUTDEVICELIST* p = devices)
            count = GetRawInputDeviceList(p, ref count, (uint)sizeof(RAWINPUTDEVICELIST));
        if (count == uint.MaxValue) return false;

        // RID_DEVICE_INFO: cbSize, dwType, then for HID: vendor, product, version, usage page, usage.
        byte* info = stackalloc byte[32];
        foreach (var device in devices.AsSpan(0, (int)count))
        {
            uint size = 32;
            *(uint*)info = size;
            if (device.Type == RIM_TYPEHID
                && GetRawInputDeviceInfoW(device.Handle, RIDI_DEVICEINFO, info, ref size) != uint.MaxValue
                && *(ushort*)(info + 20) == PageDigitizer
                && *(ushort*)(info + 22) == UsageTouchpad)
                return true;
        }
        return false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_INPUT) ReadInput(m.LParam);
        else if (m.Msg == WM_INPUT_DEVICE_CHANGE && m.WParam == GIDC_REMOVAL) Forget(m.LParam);
        base.WndProc(ref m);
    }

    void ReadInput(nint handle)
    {
        uint headerSize = (uint)sizeof(RAWINPUTHEADER);
        uint size = 0;
        if (GetRawInputData(handle, RID_INPUT, null, ref size, headerSize) != 0 || size < headerSize + 8) return;

        if (_buffer.Length < size) _buffer = new byte[size];
        fixed (byte* p = _buffer)
        {
            if (GetRawInputData(handle, RID_INPUT, p, ref size, headerSize) != size) return;
            var header = (RAWINPUTHEADER*)p;
            if (header->Type != RIM_TYPEHID || GetDevice(header->Device) is not { } device) return;

            uint reportSize = *(uint*)(p + headerSize);
            uint reportCount = *(uint*)(p + headerSize + 4);
            byte* reports = p + headerSize + 8;
            if ((ulong)reportSize * reportCount > size - headerSize - 8) return;
            for (uint i = 0; i < reportCount; i++) ReadReport(device, reports + i * reportSize, reportSize);
        }
    }

    // One frame may span several reports: only the first carries the contact count, the rest report 0.
    void ReadReport(Device device, byte* report, uint length)
    {
        if (!TryGetValue(device, PageDigitizer, 0, UsageContactCount, report, length, out uint count)) return;
        if (count > 0)
        {
            _frame.Clear();
            _pending = (int)count;
        }
        if (_pending == 0) return;

        foreach (var slot in device.Slots)
        {
            if (_pending == 0) break;
            _pending--;
            if (!IsTouching(device, slot.Collection, report, length)
                || !TryGetValue(device, PageDigitizer, slot.Collection, UsageContactId, report, length, out uint id)
                || !TryGetValue(device, PageGeneric, slot.Collection, UsageX, report, length, out uint x)
                || !TryGetValue(device, PageGeneric, slot.Collection, UsageY, report, length, out uint y))
                continue;

            _frame.Add(new Contact((int)id, Scale(x, slot.X), Scale(y, slot.Y) * slot.Y.Physical / slot.X.Physical));
        }

        if (_pending == 0) Frame?.Invoke(_frame);
    }

    static double Scale(uint value, Axis axis) => (value - (double)axis.Min) / (axis.Max - (double)axis.Min);

    static bool TryGetValue(Device device, ushort page, ushort collection, ushort usage, byte* report, uint length, out uint value) =>
        HidP_GetUsageValue(HidP_Input, page, collection, usage, out value, device.Preparsed, report, length) == HIDP_STATUS_SUCCESS;

    static bool IsTouching(Device device, ushort collection, byte* report, uint length)
    {
        ushort* usages = stackalloc ushort[16];
        uint count = 16;
        return HidP_GetUsages(HidP_Input, PageDigitizer, collection, usages, ref count, device.Preparsed, report, length) == HIDP_STATUS_SUCCESS
            && new ReadOnlySpan<ushort>(usages, (int)count).Contains(UsageTip);
    }

    Device? GetDevice(nint handle)
    {
        if (!_devices.TryGetValue(handle, out var device))
        {
            _devices[handle] = device = LoadDevice(handle);
            Log.Write(device is null ? "touchpad not readable" : $"touchpad ready, {device.Slots.Length} contacts per report");
        }
        return device;
    }

    // Touchpads can reconnect under a new handle, for example after sleep.
    void Forget(nint handle)
    {
        if (_devices.Remove(handle, out var device) && device is not null) Marshal.FreeHGlobal(device.Preparsed);
    }

    static Device? LoadDevice(nint handle)
    {
        uint size = 0;
        if (GetRawInputDeviceInfoW(handle, RIDI_PREPARSEDDATA, null, ref size) != 0 || size == 0) return null;

        // Every report from this device is parsed with it, so it is kept until the device is removed.
        nint preparsed = Marshal.AllocHGlobal((int)size);
        if (GetRawInputDeviceInfoW(handle, RIDI_PREPARSEDDATA, (void*)preparsed, ref size) != uint.MaxValue
            && ReadSlots(preparsed) is { Length: > 0 } slots)
            return new Device(preparsed, slots);

        Marshal.FreeHGlobal(preparsed);
        return null;
    }

    static Slot[] ReadSlots(nint preparsed)
    {
        if (HidP_GetCaps(preparsed, out var caps) != HIDP_STATUS_SUCCESS || caps.NumberInputValueCaps == 0) return [];

        ushort count = caps.NumberInputValueCaps;
        var values = new HIDP_VALUE_CAPS[count];
        fixed (HIDP_VALUE_CAPS* p = values)
            if (HidP_GetValueCaps(HidP_Input, p, ref count, preparsed) != HIDP_STATUS_SUCCESS) return [];

        var x = new Dictionary<ushort, Axis>();
        var y = new Dictionary<ushort, Axis>();
        foreach (var v in values.AsSpan(0, count))
        {
            if (v.UsagePage != PageGeneric || v.LogicalMax <= v.LogicalMin) continue;
            double physical = v.PhysicalMax > v.PhysicalMin
                ? (double)v.PhysicalMax - v.PhysicalMin
                : (double)v.LogicalMax - v.LogicalMin;
            var axis = new Axis(v.LogicalMin, v.LogicalMax, physical);
            if (v.Usage == UsageX) x[v.LinkCollection] = axis;
            else if (v.Usage == UsageY) y[v.LinkCollection] = axis;
        }
        return [.. x.Keys.Where(y.ContainsKey).Order().Select(c => new Slot(c, x[c], y[c]))];
    }
}
