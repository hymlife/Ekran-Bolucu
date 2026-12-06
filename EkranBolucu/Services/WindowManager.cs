using System.Text;
using System.Windows.Threading;
using EkranBolucu.Models;
using EkranBolucu.Native;
using EkranBolucu.Views;
using static EkranBolucu.Native.NativeMethods;
using static EkranBolucu.Native.WinApi;

namespace EkranBolucu.Services;

/// <summary>Büyütmeyi alana oturtur, eski boyuta döndürür, Shift+sürükle ile alana yerleştirir.</summary>
public sealed class WindowManager : IDisposable
{
    private sealed record SnapInfo(PxRect Zone, RECT Restore);

    private const uint EVT_MOVESIZESTART = 0x000A, EVT_MOVESIZEEND = 0x000B, EVT_DESTROY = 0x8001, EVT_LOCATION = 0x800B;
    private const uint SWP_FLAGS = 0x0004 | 0x0010 | 0x0200; // NOZORDER | NOACTIVATE | NOOWNERZORDER

    private WinEventProc? _proc;
    private readonly List<IntPtr> _hooks = new();
    private readonly Dictionary<IntPtr, SnapInfo> _snapped = new();
    private readonly HashSet<string> _warned = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(40) };

    private IntPtr _dragWnd;
    private DragOverlay? _overlay;
    private PxRect? _target;
    private (string key, int idx)? _anchor;

    private sealed class FsInfo { public int Tries; public bool Warned; }
    private readonly Dictionary<IntPtr, FsInfo> _fs = new();
    private readonly Dictionary<IntPtr, DispatcherTimer> _fsTimers = new();

    public static void Log(string m)
    {
        try { System.IO.File.AppendAllText(System.IO.Path.Combine(SettingsService.Dir, "log.txt"), DateTime.Now.ToString("HH:mm:ss.fff") + " " + m + Environment.NewLine); } catch { }
    }

    private static AppSettings S => App.Settings.Current;

    public WindowManager() => _timer.Tick += (_, _) => DragTick();

    public void Start()
    {
        _proc = OnEvent;
        _hooks.Add(SetWinEventHook(EVT_MOVESIZESTART, EVT_MOVESIZEEND, IntPtr.Zero, _proc, 0, 0, 2));
        _hooks.Add(SetWinEventHook(EVT_LOCATION, EVT_LOCATION, IntPtr.Zero, _proc, 0, 0, 2));
        _hooks.Add(SetWinEventHook(EVT_DESTROY, EVT_DESTROY, IntPtr.Zero, _proc, 0, 0, 2));
    }

    private void OnEvent(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (hwnd == IntPtr.Zero || idObject != 0 || idChild != 0) return;
        try
        {
            switch (evt)
            {
                case EVT_LOCATION:
                    if (S.FullscreenInZone && (_fs.ContainsKey(hwnd) || LooksFullscreen(hwnd))) { ScheduleFs(hwnd); break; }
                    if (IsZoomed(hwnd)) HandleMaximize(hwnd);
                    break;
                case EVT_MOVESIZESTART: HandleMoveStart(hwnd); break;
                case EVT_MOVESIZEEND: HandleMoveEnd(hwnd); break;
                case EVT_DESTROY: _snapped.Remove(hwnd); _fs.Remove(hwnd); break;
            }
        }
        catch { /* bir pencere yüzünden uygulama düşmesin */ }
    }

    // ---------------- Büyütme ----------------
    private void HandleMaximize(IntPtr hwnd)
    {
        if (!S.Enabled || !IsCandidate(hwnd)) return;
        bool shift = KeyDown(0x10);

        if (_snapped.TryGetValue(hwnd, out var info))
        {   // Alandaki pencerede tekrar büyüt: eski boyuta dön (Shift = gerçek büyütme)
            _snapped.Remove(hwnd);
            if (shift) return;
            ShowWindow(hwnd, 9);
            SetOuter(hwnd, info.Restore);
            return;
        }
        if (shift) return;

        var monitors = App.Monitors.GetMonitors();
        var m = monitors.FirstOrDefault(x => x.Handle == MonitorFromWindow(hwnd, 2));
        if (m == null) return;
        var layout = App.Layouts.Resolve(App.Layouts.GetMonitorLayoutId(m.Key));
        if (layout == null || layout.Zones.Count == 0) return;
        var rects = LayoutService.ToPixels(layout, m);

        var wp = new WINDOWPLACEMENT { length = System.Runtime.InteropServices.Marshal.SizeOf<WINDOWPLACEMENT>() };
        GetWindowPlacement(hwnd, ref wp);
        var normal = WorkspaceToScreen(wp.rcNormal);
        GetCursorPos(out var pt);
        bool cursorIn = pt.X >= normal.Left && pt.X < normal.Right && pt.Y >= normal.Top && pt.Y < normal.Bottom;
        int zi = cursorIn ? Nearest(rects, pt.X, pt.Y)
                          : Nearest(rects, (normal.Left + normal.Right) / 2, (normal.Top + normal.Bottom) / 2);

        ShowWindow(hwnd, 9); // SW_RESTORE
        if (IsZoomed(hwnd)) { NotifyUnmovable(hwnd); return; }
        PlaceVisible(hwnd, rects[zi]);
        _snapped[hwnd] = new SnapInfo(rects[zi], normal);
    }

    // ---------------- Deneysel: alan içinde tam ekran ----------------
    private static bool CaptionLess(IntPtr h) => (GetWindowLong(h, -16) & 0xC00000) != 0xC00000;

    private static bool CoversMonitor(IntPtr h, out RECT rc, out RECT mon)
    {
        mon = default; GetWindowRect(h, out rc);
        var mi = new MONITORINFOEX { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFOEX>() };
        if (!GetMonitorInfo(MonitorFromWindow(h, 2), ref mi)) return false;
        mon = mi.rcMonitor;
        return rc.Left <= mon.Left && rc.Top <= mon.Top && rc.Right >= mon.Right && rc.Bottom >= mon.Bottom;
    }

    /// <summary>Ucuz ön kontrol: başlıksız ve monitörü tamamen kaplayan, görünür bir pencere mi?</summary>
    private static bool LooksFullscreen(IntPtr h) => IsWindowVisible(h) && CaptionLess(h) && CoversMonitor(h, out _, out _);

    private void ScheduleFs(IntPtr hwnd)
    {
        if (_fsTimers.ContainsKey(hwnd)) return;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        t.Tick += (_, _) => { t.Stop(); _fsTimers.Remove(hwnd); try { CheckFullscreen(hwnd); } catch { } };
        _fsTimers[hwnd] = t; t.Start();
    }

    private void CheckFullscreen(IntPtr hwnd)
    {
        if (!S.Enabled || !S.FullscreenInZone) return;
        bool full = CoversMonitor(hwnd, out var rc, out var mon);
        Log($"fs-check {ProcessName(hwnd)} full={full} captionless={CaptionLess(hwnd)} zoomed={IsZoomed(hwnd)} rect={rc.Left},{rc.Top},{rc.Right},{rc.Bottom} known={_fs.ContainsKey(hwnd)}");
        if (_fs.TryGetValue(hwnd, out var fi))
        {
            if (!CaptionLess(hwnd)) { _fs.Remove(hwnd); return; }          // tam ekrandan çıkıldı
            if (!full) { fi.Tries = 0; return; }                            // alanda duruyor
            if (++fi.Tries > 4)
            {
                if (!fi.Warned) { fi.Warned = true; App.Notify("Tam ekran alana sığdırılamadı", $"{ProcessName(hwnd)} boyutu geri alıyor. Alternatif: 'Windowed' Chrome eklentisi."); }
                return;
            }
        }
        else
        {
            if (!full || !CaptionLess(hwnd) || !IsWindowVisible(hwnd)) return;
            if (!IsCandidate(hwnd, false)) { Log("fs: IsCandidate=false"); return; }
            var name = ProcessName(hwnd);
            if (!S.FullscreenProcesses.Any(x => string.Equals(x.Trim(), name, StringComparison.OrdinalIgnoreCase))) return;
            fi = new FsInfo(); _fs[hwnd] = fi;
        }

        var monitors = App.Monitors.GetMonitors();
        var m = monitors.FirstOrDefault(x => x.Handle == MonitorFromWindow(hwnd, 2));
        var layout = m == null ? null : App.Layouts.Resolve(App.Layouts.GetMonitorLayoutId(m.Key));
        if (m == null || layout == null || layout.Zones.Count == 0) { _fs.Remove(hwnd); return; }
        var rects = LayoutService.ToPixels(layout, m);

        PxRect z;
        if (_snapped.TryGetValue(hwnd, out var sn)) z = sn.Zone;
        else
        {
            var wp = new WINDOWPLACEMENT { length = System.Runtime.InteropServices.Marshal.SizeOf<WINDOWPLACEMENT>() };
            GetWindowPlacement(hwnd, ref wp);
            var normal = WorkspaceToScreen(wp.rcNormal);
            GetCursorPos(out var pt);
            bool cursorIn = pt.X >= normal.Left && pt.X < normal.Right && pt.Y >= normal.Top && pt.Y < normal.Bottom;
            z = rects[cursorIn ? Nearest(rects, pt.X, pt.Y) : Nearest(rects, (normal.Left + normal.Right) / 2, (normal.Top + normal.Bottom) / 2)];
        }
        bool ok = SetWindowPos(hwnd, IntPtr.Zero, z.X, z.Y, z.W, z.H, SWP_FLAGS);
        Log($"fs: zone={z.X},{z.Y},{z.W},{z.H} ok={ok}");
        VerifyFs(hwnd, z, 1);
    }

    private void VerifyFs(IntPtr hwnd, PxRect z, int method)
    {
        var vt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        vt.Tick += (_, _) =>
        {
            vt.Stop();
            if (!_fs.ContainsKey(hwnd)) return;
            GetWindowRect(hwnd, out var r);
            bool stuck = r.Width >= z.W + 50 || r.Height >= z.H + 50;
            Log($"fs: yontem{method - 1} sonrasi rect={r.Left},{r.Top},{r.Right},{r.Bottom} stuck={stuck}");
            if (stuck && method > 3)
            {
                if (_warned.Add("fs:" + ProcessName(hwnd)))
                    App.Notify("Tam ekran alana sığdırılamadı", $"{ProcessName(hwnd)} tam ekranda pencere boyutunu zorla koruyor. Öneri: 'Windowed' Chrome eklentisi (README).");
                return;
            }
            if (!stuck) return;
            if (method == 1) { bool ok = MoveWindow(hwnd, z.X, z.Y, z.W, z.H, true); Log($"fs: yontem2 MoveWindow ok={ok}"); }
            else if (method == 2)
            {
                var wp = new WINDOWPLACEMENT { length = System.Runtime.InteropServices.Marshal.SizeOf<WINDOWPLACEMENT>() };
                GetWindowPlacement(hwnd, ref wp);
                wp.showCmd = 1; wp.rcNormal = new RECT { Left = z.X, Top = z.Y, Right = z.X + z.W, Bottom = z.Y + z.H };
                bool ok = SetWindowPlacement(hwnd, ref wp); Log($"fs: yontem3 SetWindowPlacement ok={ok}");
            }
            VerifyFs(hwnd, z, method + 1);
        };
        vt.Start();
    }

    /// <summary>Kısayol eylemi: farenin altındaki pencereyi farenin bulunduğu alana oturtur; alandaysa eski boyuta döndürür.</summary>
    public void SnapUnderCursor()
    {
        GetCursorPos(out var pt);
        var h = WindowFromPoint(pt); if (h == IntPtr.Zero) return;
        h = GetAncestor(h, 2);
        if (h == IntPtr.Zero || !IsCandidate(h, false)) return;
        var m = App.Monitors.GetMonitors().FirstOrDefault(x => pt.X >= x.X && pt.X < x.X + x.Width && pt.Y >= x.Y && pt.Y < x.Y + x.Height);
        var layout = m == null ? null : App.Layouts.Resolve(App.Layouts.GetMonitorLayoutId(m.Key));
        if (m == null || layout == null || layout.Zones.Count == 0) return;
        var rects = LayoutService.ToPixels(layout, m);
        var z = rects[Nearest(rects, pt.X, pt.Y)];

        if (_snapped.TryGetValue(h, out var info) && info.Zone == z)
        {   // aynı alanda tekrar: eski boyuta dön
            _snapped.Remove(h); SetOuter(h, info.Restore); return;
        }
        RECT restore;
        if (IsZoomed(h))
        {
            var wp = new WINDOWPLACEMENT { length = System.Runtime.InteropServices.Marshal.SizeOf<WINDOWPLACEMENT>() };
            GetWindowPlacement(h, ref wp); restore = WorkspaceToScreen(wp.rcNormal);
            ShowWindow(h, 9);
        }
        else if (_snapped.TryGetValue(h, out var old)) restore = old.Restore;
        else GetWindowRect(h, out restore);
        PlaceVisible(h, z);
        _snapped[h] = new SnapInfo(z, restore);
    }

    // ---------------- Sürükle-bırak ----------------
    private void HandleMoveStart(IntPtr hwnd)
    {
        _dragWnd = IntPtr.Zero;
        if (!S.Enabled || !IsCandidate(hwnd) || IsZoomed(hwnd)) return;
        GetCursorPos(out var pt);
        SendMessageTimeout(hwnd, 0x84, IntPtr.Zero, (IntPtr)(((pt.Y & 0xFFFF) << 16) | (pt.X & 0xFFFF)), 2, 50, out var hit);
        int h = (int)hit;
        if (h >= 10 && h <= 17) return; // kenardan boyutlandırma, taşıma değil

        _dragWnd = hwnd;
        if (S.RestoreOnDragOut && _snapped.TryGetValue(hwnd, out var info))
        {
            _snapped.Remove(hwnd);
            GetWindowRect(hwnd, out var cur);
            int w = info.Restore.Width, hh = info.Restore.Height;
            double fx = (pt.X - cur.Left) / (double)Math.Max(1, cur.Width);
            SetWindowPos(hwnd, IntPtr.Zero, (int)(pt.X - fx * w), cur.Top, w, hh, SWP_FLAGS);
        }
        _timer.Start();
    }

    private void DragTick()
    {
        if (_dragWnd == IntPtr.Zero) { _timer.Stop(); return; }
        if (!KeyHeld(S.DragTriggerKey)) { _overlay?.Hide(); _target = null; _anchor = null; return; }

        var monitors = App.Monitors.GetMonitors();
        _overlay ??= new DragOverlay(monitors);
        _overlay.Show();
        GetCursorPos(out var pt);
        var m = monitors.FirstOrDefault(x => pt.X >= x.X && pt.X < x.X + x.Width && pt.Y >= x.Y && pt.Y < x.Y + x.Height);
        var layout = m == null ? null : App.Layouts.Resolve(App.Layouts.GetMonitorLayoutId(m.Key));
        if (m == null || layout == null) { _target = null; _overlay.Highlight("", new()); return; }

        var rects = LayoutService.ToPixels(layout, m);
        int cur = Nearest(rects, pt.X, pt.Y);
        if (KeyHeld(S.SpanKey)) { _anchor ??= (m.Key, cur); } else _anchor = null;
        PxRect t = rects[cur];
        if (_anchor is { } a && a.key == m.Key && a.idx < rects.Count) t = Union(rects[a.idx], rects[cur]);
        _target = t;
        var hl = new HashSet<int>();
        for (int i = 0; i < rects.Count; i++)
        {
            int cx = rects[i].X + rects[i].W / 2, cy = rects[i].Y + rects[i].H / 2;
            if (cx >= t.X && cx <= t.X + t.W && cy >= t.Y && cy <= t.Y + t.H) hl.Add(i);
        }
        _overlay.Highlight(m.Key, hl);
    }

    private void HandleMoveEnd(IntPtr hwnd)
    {
        if (_dragWnd != hwnd) return;
        _dragWnd = IntPtr.Zero; _timer.Stop();
        _overlay?.Close(); _overlay = null; _anchor = null;
        var t = _target; _target = null;
        _snapped.Remove(hwnd);
        if (t is PxRect r && S.Enabled && KeyHeld(S.DragTriggerKey))
        {
            GetWindowRect(hwnd, out var cur);
            PlaceVisible(hwnd, r);
            _snapped[hwnd] = new SnapInfo(r, cur);
        }
    }

    // ---------------- Yardımcılar ----------------
    private static bool KeyHeld(string name) => name switch
    {
        "Shift" => KeyDown(0x10), "Ctrl" => KeyDown(0x11), "Alt" => KeyDown(0x12), _ => false
    };

    private static PxRect Union(PxRect a, PxRect b)
    {
        int x0 = Math.Min(a.X, b.X), y0 = Math.Min(a.Y, b.Y), x1 = Math.Max(a.X + a.W, b.X + b.W), y1 = Math.Max(a.Y + a.H, b.Y + b.H);
        return new PxRect(x0, y0, x1 - x0, y1 - y0);
    }

    /// <summary>Noktayı içeren alan; boşlukta kalırsa en yakın alan.</summary>
    public static int Nearest(List<PxRect> rects, int x, int y)
    {
        int best = 0; long bd = long.MaxValue;
        for (int i = 0; i < rects.Count; i++)
        {
            var r = rects[i];
            long dx = x < r.X ? r.X - x : x > r.X + r.W ? x - (r.X + r.W) : 0;
            long dy = y < r.Y ? r.Y - y : y > r.Y + r.H ? y - (r.Y + r.H) : 0;
            long d = dx * dx + dy * dy;
            if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    // rcNormalPosition "çalışma alanı" koordinatındadır: ana monitörün çalışma alanı başlangıcına göre.
    private static RECT WorkspaceToScreen(RECT r)
    {
        var mi = new MONITORINFOEX { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFOEX>() };
        GetMonitorInfo(MonitorFromPoint(new POINT(), 1), ref mi);
        int dx = mi.rcWork.Left - mi.rcMonitor.Left, dy = mi.rcWork.Top - mi.rcMonitor.Top;
        return new RECT { Left = r.Left + dx, Right = r.Right + dx, Top = r.Top + dy, Bottom = r.Bottom + dy };
    }

    /// <summary>Görünür dikdörtgeni, DWM görünmez kenarlıklarını telafi ederek uygular.</summary>
    private static void PlaceVisible(IntPtr hwnd, PxRect t)
    {
        GetWindowRect(hwnd, out var rc);
        var f = rc;
        if (DwmGetWindowAttribute(hwnd, 9, out RECT fb, System.Runtime.InteropServices.Marshal.SizeOf<RECT>()) == 0) f = fb;
        int l = f.Left - rc.Left, tp = f.Top - rc.Top, r = rc.Right - f.Right, b = rc.Bottom - f.Bottom;
        SetWindowPos(hwnd, IntPtr.Zero, t.X - l, t.Y - tp, t.W + l + r, t.H + tp + b, SWP_FLAGS);
    }

    private static void SetOuter(IntPtr hwnd, RECT r) =>
        SetWindowPos(hwnd, IntPtr.Zero, r.Left, r.Top, r.Width, r.Height, SWP_FLAGS);

    private static readonly string[] SkipClasses = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };
    private static readonly uint OwnPid = (uint)Environment.ProcessId;

    private static bool IsCandidate(IntPtr hwnd, bool requireMaxBox = true)
    {
        if (!IsWindowVisible(hwnd) || GetAncestor(hwnd, 2) != hwnd || GetWindow(hwnd, 4) != IntPtr.Zero) return false;
        int style = GetWindowLong(hwnd, -16), ex = GetWindowLong(hwnd, -20);
        if ((requireMaxBox && (style & 0x10000) == 0) || (style & 0x40000000) != 0 || (ex & 0x80) != 0) return false; // MAXIMIZEBOX yok / CHILD / TOOLWINDOW
        if (DwmGetWindowAttribute(hwnd, 14, out int cloaked, 4) == 0 && cloaked != 0) return false;
        var sb = new StringBuilder(64); GetClassName(hwnd, sb, 64);
        if (SkipClasses.Contains(sb.ToString())) return false;
        GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == OwnPid) return false;
        if (S.ExcludedProcesses.Count > 0)
        {
            var name = ProcessName(hwnd);
            if (S.ExcludedProcesses.Any(x => string.Equals(x.Trim(), name, StringComparison.OrdinalIgnoreCase))) return false;
        }
        return true;
    }

    private void NotifyUnmovable(IntPtr hwnd)
    {
        string n = ProcessName(hwnd);
        if (_warned.Add(n))
            App.Notify("Pencere taşınamadı", $"{n} yönetici olarak çalışıyor olabilir. Ayarlardan EkranBölücü'yü yönetici olarak başlatın.");
    }

    public void Dispose()
    {
        _timer.Stop(); _overlay?.Close();
        foreach (var h in _hooks) if (h != IntPtr.Zero) UnhookWinEvent(h);
    }
}
