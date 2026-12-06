using System.Runtime.InteropServices;

namespace EkranBolucu.Native;

internal static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; public int Width => Right - Left; public int Height => Bottom - Top; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFOEX
    {
        public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref RECT rect, IntPtr data);

    [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc proc, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX info);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplayDevices(string? device, uint index, ref DISPLAY_DEVICE dd, uint flags);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr hMonitor, int type, out uint dpiX, out uint dpiY);

    public const uint EDD_GET_DEVICE_INTERFACE_NAME = 1;
    public const uint MONITORINFOF_PRIMARY = 1;
}

internal static class WinPos
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr h, int idx);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr h, int idx, int val);

    /// <summary>Pencereyi DPI'dan bağımsız olarak fiziksel piksel koordinatlarına yerleştirir.</summary>
    public static void Place(System.Windows.Window w, int x, int y, int cx, int cy, bool noActivate = false, bool clickThrough = false)
    {
        var h = new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();
        if (clickThrough || noActivate)
        {
            int ex = GetWindowLong(h, -20);
            ex |= 0x80;                     // WS_EX_TOOLWINDOW
            if (noActivate) ex |= 0x08000000; // WS_EX_NOACTIVATE
            if (clickThrough) ex |= 0x20;     // WS_EX_TRANSPARENT
            SetWindowLong(h, -20, ex);
        }
        SetWindowPos(h, new IntPtr(-1), x, y, cx, cy, 0x0010); // HWND_TOPMOST, SWP_NOACTIVATE
    }

    /// <summary>Yalnızca konum/boyut (topmost bandında, etkinleştirmeden).</summary>
    public static void Move(System.Windows.Window w, int x, int y, int cx, int cy)
    {
        var h = new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();
        SetWindowPos(h, new IntPtr(-1), x, y, cx, cy, 0x0010);
    }
}
