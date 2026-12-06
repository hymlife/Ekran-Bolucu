using System.Runtime.InteropServices;
using System.Windows;
using EkranBolucu.Models;
using static EkranBolucu.Native.WinApi;

namespace EkranBolucu.Services;

/// <summary>Ayrı thread'de WH_MOUSE_LL + WH_KEYBOARD_LL. Callback'ler hızlıdır; işler UI thread'ine bırakılır.</summary>
public sealed class InputHookService : IDisposable
{
    private Thread? _thread;
    private uint _tid;
    private IntPtr _mh, _kh;
    private HookProc? _mp, _kp; // GC'den korunmalı
    private volatile HotkeyBinding[] _bindings = Array.Empty<HotkeyBinding>();
    private volatile Action<HotkeyBinding?>? _capture;
    private readonly HashSet<string> _swallowMouse = new();
    private readonly HashSet<int> _swallowKeys = new();
    private static AppSettings S => App.Settings.Current;

    public void Start()
    {
        Reload();
        _thread = new Thread(Run) { IsBackground = true, Name = "EkranBolucu.Input" };
        _thread.Start();
    }

    private void Run()
    {
        _tid = GetCurrentThreadId();
        _mp = MouseProc; _kp = KeyProc;
        var mod = GetModuleHandle(null);
        _mh = SetWindowsHookEx(14, _mp, mod, 0);
        _kh = SetWindowsHookEx(13, _kp, mod, 0);
        while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
        if (_mh != IntPtr.Zero) UnhookWindowsHookEx(_mh);
        if (_kh != IntPtr.Zero) UnhookWindowsHookEx(_kh);
    }

    public void Reload() => _bindings = S.Bindings.ToArray();

    // ---- Atama ----
    public string Describe(string action) => S.Bindings.FirstOrDefault(b => b.Action == action)?.Display() ?? "Atanmadı";

    public void SetBinding(string action, HotkeyBinding b)
    {
        b.Action = action;
        S.Bindings.RemoveAll(x => x.Action == action || x.SameTrigger(b));
        S.Bindings.Add(b); App.Settings.Save(); Reload();
    }

    public void ClearBinding(string action) { S.Bindings.RemoveAll(x => x.Action == action); App.Settings.Save(); Reload(); }

    /// <summary>Bir sonraki tuşu / fare yan tuşunu yakalar. Esc iptal eder (null döner).</summary>
    public void BeginCapture(Action<HotkeyBinding?> done) => _capture = done;
    public void CancelCapture() => _capture = null;

    private static int Mods() =>
        (KeyDown(0x11) ? 1 : 0) | (KeyDown(0x12) ? 2 : 0) | (KeyDown(0x10) ? 4 : 0) | (KeyDown(0x5B) || KeyDown(0x5C) ? 8 : 0);

    private static void Post(Action a) => Application.Current?.Dispatcher.BeginInvoke(a);

    private IntPtr MouseProc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            int msg = (int)w; string? btn = null; bool down = false, up = false;
            if (msg == 0x20B || msg == 0x20C)
            {
                var d = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(l);
                int x = (int)(d.mouseData >> 16);
                btn = x == 1 ? "XButton1" : x == 2 ? "XButton2" : null; down = msg == 0x20B; up = !down;
            }
            else if (msg == 0x207 || msg == 0x208) { btn = "Middle"; down = msg == 0x207; up = !down; }

            if (btn != null)
            {
                if (down)
                {
                    var cap = _capture;
                    if (cap != null)
                    {
                        _capture = null; var b = new HotkeyBinding { Mouse = btn, Mods = Mods() };
                        _swallowMouse.Add(btn); Post(() => cap(b)); return (IntPtr)1;
                    }
                    int mods = Mods();
                    var hit = _bindings.FirstOrDefault(b => b.Mouse == btn && b.Mods == mods);
                    if (hit != null)
                    {
                        var act = hit.Action; Post(() => ActionRegistry.Run(act));
                        if (S.BlockMouseButton) { _swallowMouse.Add(btn); return (IntPtr)1; }
                    }
                }
                else if (up && _swallowMouse.Remove(btn)) return (IntPtr)1;
            }
        }
        return CallNextHookEx(_mh, code, w, l);
    }

    private IntPtr KeyProc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(l);
            int vk = (int)k.vkCode, msg = (int)w;
            bool down = msg == 0x100 || msg == 0x104, up = msg == 0x101 || msg == 0x105;
            bool modifier = vk is 0x10 or 0xA0 or 0xA1 or 0x11 or 0xA2 or 0xA3 or 0x12 or 0xA4 or 0xA5 or 0x5B or 0x5C;
            if (!modifier)
            {
                if (down)
                {
                    if (_swallowKeys.Contains(vk)) return (IntPtr)1; // tekrar eden basış
                    var cap = _capture;
                    if (cap != null)
                    {
                        _capture = null; _swallowKeys.Add(vk);
                        var b = vk == 0x1B ? null : new HotkeyBinding { Vk = vk, Mods = Mods() };
                        Post(() => cap(b)); return (IntPtr)1;
                    }
                    int mods = Mods();
                    var hit = _bindings.FirstOrDefault(b => b.Mouse == null && b.Vk == vk && b.Mods == mods);
                    if (hit != null) { var act = hit.Action; _swallowKeys.Add(vk); Post(() => ActionRegistry.Run(act)); return (IntPtr)1; }
                }
                else if (up && _swallowKeys.Remove(vk)) return (IntPtr)1;
            }
        }
        return CallNextHookEx(_kh, code, w, l);
    }

    public void Dispose()
    {
        if (_tid != 0) PostThreadMessage(_tid, 0x0012, IntPtr.Zero, IntPtr.Zero); // WM_QUIT
    }
}
