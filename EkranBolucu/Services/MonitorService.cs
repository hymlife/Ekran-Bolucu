using EkranBolucu.Models;
using Microsoft.Win32;
using static EkranBolucu.Native.NativeMethods;

namespace EkranBolucu.Services;

public sealed class MonitorService : IDisposable
{
    public event Action? MonitorsChanged;

    public MonitorService() => SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

    private void OnDisplayChanged(object? s, EventArgs e) => MonitorsChanged?.Invoke();

    public List<MonitorModel> GetMonitors()
    {
        var list = new List<MonitorModel>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr dc, ref RECT r, IntPtr d) =>
        {
            var mi = new MONITORINFOEX { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFOEX>() };
            if (!GetMonitorInfo(h, ref mi)) return true;

            var dd = new DISPLAY_DEVICE { cb = System.Runtime.InteropServices.Marshal.SizeOf<DISPLAY_DEVICE>() };
            string id = mi.szDevice, name = "";
            if (EnumDisplayDevices(mi.szDevice, 0, ref dd, EDD_GET_DEVICE_INTERFACE_NAME))
            {
                id = string.IsNullOrEmpty(dd.DeviceID) ? mi.szDevice : dd.DeviceID;
                name = dd.DeviceString;
            }

            int scale = 100;
            if (GetDpiForMonitor(h, 0, out uint dx, out _) == 0) scale = (int)Math.Round(dx / 96.0 * 100);

            list.Add(new MonitorModel
            {
                Handle = h, DeviceName = mi.szDevice, DeviceId = id, FriendlyName = name,
                X = mi.rcMonitor.Left, Y = mi.rcMonitor.Top,
                Width = mi.rcMonitor.Width, Height = mi.rcMonitor.Height,
                WorkX = mi.rcWork.Left, WorkY = mi.rcWork.Top, WorkW = mi.rcWork.Width, WorkH = mi.rcWork.Height,
                ScalePercent = scale, IsPrimary = (mi.dwFlags & MONITORINFOF_PRIMARY) != 0,
                Number = ParseNumber(mi.szDevice, list.Count + 1)
            });
            return true;
        }, IntPtr.Zero);
        return list.OrderBy(m => m.Number).ToList();
    }

    // "\\.\DISPLAY2" → 2 (Windows ayarlarındaki numaralandırma)
    private static int ParseNumber(string dev, int fallback)
    {
        int i = dev.LastIndexOf("DISPLAY", StringComparison.OrdinalIgnoreCase);
        return i >= 0 && int.TryParse(dev[(i + 7)..], out int n) ? n : fallback;
    }

    public void Dispose() => SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
}
