using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using EkranBolucu.Models;
using EkranBolucu.Native;
using static EkranBolucu.Native.NativeMethods;
using static EkranBolucu.Native.WinApi;

namespace EkranBolucu.Services;

/// <summary>Her zaman üstte + pencereyi takip eden renkli çerçeve.</summary>
public sealed class TopmostService : IDisposable
{
    private sealed class Pin { public Window Win = null!; public Border Frame = null!; public RECT Last; public bool Visible; }
    private readonly Dictionary<IntPtr, Pin> _pins = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private static AppSettings S => App.Settings.Current;
    private static readonly string[] Skip =
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland",
        "XamlExplorerHostIslandWindow", "Windows.UI.Core.CoreWindow", "tooltips_class32", "#32768", "ForegroundStaging", "ApplicationManager_DesktopShellWindow"
    };
    private string _colorCache = ""; private Brush _brush = Brushes.DodgerBlue;

    public TopmostService() => _timer.Tick += (_, _) => Tick();

    private static IntPtr Target()
    {
        IntPtr h;
        if (S.AotTarget == "Active") h = GetForegroundWindow();
        else { GetCursorPos(out var pt); h = WindowFromPoint(pt); if (h != IntPtr.Zero) h = GetAncestor(h, 2); }
        if (h == IntPtr.Zero) return h;
        var sb = new StringBuilder(64); GetClassName(h, sb, 64);
        if (Skip.Contains(sb.ToString())) return IntPtr.Zero;
        GetWindowThreadProcessId(h, out uint pid);
        return pid == (uint)Environment.ProcessId ? IntPtr.Zero : h;
    }

    public void Toggle()
    {
        var h = Target(); if (h == IntPtr.Zero) return;
        bool top = (GetWindowLong(h, -20) & 0x8) != 0;
        // Önce sessiz dene; tutmazsa etkinleştirerek ve pencereyi göstererek yeniden dene
        uint[] attempts = { 0x0001 | 0x0002 | 0x0010, 0x0001 | 0x0002, 0x0001 | 0x0002 | 0x0040 };
        bool now = top; int err = 0, tried = 0;
        foreach (var f in attempts)
        {
            tried++;
            SetWindowPos(h, new IntPtr(top ? -2 : -1), 0, 0, 0, 0, f);
            err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            now = (GetWindowLong(h, -20) & 0x8) != 0;
            if (now != top) break;
            System.Threading.Thread.Sleep(30);
        }
        var csb = new StringBuilder(64); GetClassName(h, csb, 64);
        GetWindowRect(h, out var wr);
        WindowManager.Log($"aot: hwnd={h} sinif={csb} proc={ProcessName(h)} onceki={top} sonraki={now} deneme={tried} err={err} stil=0x{GetWindowLong(h, -16):X8} rect={wr.Left},{wr.Top},{wr.Right},{wr.Bottom}");
        if (now == top)
        {
            App.Notify("Pencere üstte sabitlenemedi", $"{ProcessName(h)} ({csb}). Pencere yönetici yetkisinde veya sistem penceresi olabilir.");
            return;
        }
        if (now) AddPin(h); else RemovePin(h);
    }

    private void AddPin(IntPtr h)
    {
        if (_pins.ContainsKey(h)) return;
        var frame = new Border { IsHitTestVisible = false };
        var w = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false,
            Topmost = true, ShowActivated = false, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -10000, Top = -10000, Width = 50, Height = 50, Content = frame
        };
        w.SourceInitialized += (_, _) => WinPos.Place(w, -10000, -10000, 50, 50, true, true);
        w.Show(); w.Hide();
        _pins[h] = new Pin { Win = w, Frame = frame };
        if (!_timer.IsEnabled) _timer.Start();
        Tick();
    }

    private void RemovePin(IntPtr h)
    {
        if (!_pins.Remove(h, out var p)) return;
        p.Win.Close();
        if (_pins.Count == 0) _timer.Stop();
    }

    private void Tick()
    {
        if (S.BorderColor != _colorCache)
        {
            _colorCache = S.BorderColor;
            try { _brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(S.BorderColor)); } catch { _brush = Brushes.DodgerBlue; }
        }
        foreach (var h in _pins.Keys.ToList())
        {
            var p = _pins[h];
            if (!IsWindow(h) || (GetWindowLong(h, -20) & 0x8) == 0) { RemovePin(h); continue; } // kapandı veya başkası kaldırdı
            bool show = S.BorderEnabled && IsWindowVisible(h) && !IsIconic(h);
            if (!show) { if (p.Visible) { p.Win.Hide(); p.Visible = false; } continue; }

            RECT r;
            if (DwmGetWindowAttribute(h, 9, out RECT fb, System.Runtime.InteropServices.Marshal.SizeOf<RECT>()) == 0) r = fb; else GetWindowRect(h, out r);
            int t = Math.Clamp(S.BorderThickness, 1, 12);
            double dpi = VisualTreeHelper.GetDpi(p.Win).DpiScaleX;
            p.Frame.BorderBrush = _brush; p.Frame.BorderThickness = new Thickness(t / dpi);
            p.Frame.CornerRadius = new CornerRadius((t + 8) / dpi);
            if (!p.Visible) { p.Win.Show(); p.Visible = true; p.Last = default; }
            if (r.Left != p.Last.Left || r.Top != p.Last.Top || r.Right != p.Last.Right || r.Bottom != p.Last.Bottom)
            {   // çerçeve pencerenin DIŞINDA çizilir; böylece pencereyle üst üste binmez
                WinPos.Move(p.Win, r.Left - t, r.Top - t, r.Width + 2 * t, r.Height + 2 * t);
                p.Last = r;
            }
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        const uint F = 0x0001 | 0x0002 | 0x0010;
        foreach (var kv in _pins) { SetWindowPos(kv.Key, new IntPtr(-2), 0, 0, 0, 0, F); kv.Value.Win.Close(); }
        _pins.Clear();
    }
}
