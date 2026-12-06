using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using EkranBolucu.Services;
using Hardcodet.Wpf.TaskbarNotification;

namespace EkranBolucu;

public partial class App : Application
{
    private const string MutexName = "EkranBolucu_SingleInstance";
    private const string ShowEventName = "EkranBolucu_ShowWindow";
    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private TaskbarIcon? _tray;
    private MainWindow? _window;

    public static SettingsService Settings { get; } = new();
    public static MonitorService Monitors { get; private set; } = null!;
    public static LayoutService Layouts { get; } = new();
    private static App Inst => (App)Current;
    private WindowManager? _wm;
    private InputHookService? _input;
    private TopmostService? _top;
    private MenuItem? _enabledItem;

    public static WindowManager WindowMgr => Inst._wm!;
    public static InputHookService Input => Inst._input!;
    public static TopmostService Topmost => Inst._top!;
    public static void ShowMainWindow() => Inst.ShowWindow();

    public static void ToggleEnabled()
    {
        Settings.Current.Enabled = !Settings.Current.Enabled; Settings.Save();
        if (Inst._enabledItem != null) Inst._enabledItem.IsChecked = Settings.Current.Enabled;
        Inst._tray?.ShowBalloonTip("EkranBölücü", Settings.Current.Enabled ? "Etkin" : "Devre dışı", BalloonIcon.Info);
    }

    public static void Notify(string title, string text) =>
        Inst._tray?.ShowBalloonTip(title, text, BalloonIcon.Warning);

    public static bool IsAdmin =>
        new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

    public static void RestartAsAdmin()
    {
        if (IsAdmin) return;
        try
        {
            Inst._mutex?.ReleaseMutex();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" });
            Inst.ExitApp();
        }
        catch { /* UAC iptal edildi */ try { Inst._mutex = new Mutex(true, MutexName); } catch { } }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Settings.Load();
        if (Settings.Current.StartAsAdmin && !IsAdmin && !e.Args.Contains("--elevated"))
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!, string.Join(" ", e.Args.Append("--elevated"))) { UseShellExecute = true, Verb = "runas" });
                Shutdown(); return;
            }
            catch { /* UAC reddedildi: normal yetkiyle devam */ }
        }
        _mutex = new Mutex(true, MutexName, out bool first);
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        if (!first)
        {   // Mevcut örneği öne getir
            _showEvent.Set();
            Shutdown();
            return;
        }
        var t = new Thread(() => { while (_showEvent.WaitOne()) Dispatcher.Invoke(ShowWindow); }) { IsBackground = true };
        t.Start();

        Settings.Load(); Layouts.Load();
        Monitors = new MonitorService();
        _window = new MainWindow();
        BuildTray();
        _wm = new WindowManager(); _wm.Start();
        _top = new TopmostService();
        _input = new InputHookService(); _input.Start();
        if (System.Diagnostics.Process.GetProcessesByName("PowerToys.FancyZones").Length > 0)
            Notify("PowerToys FancyZones çalışıyor", "EkranBölücü ile çakışabilir. FancyZones'u kapatmanız önerilir.");
        if (!e.Args.Contains("--tray")) ShowWindow();
    }

    public void ShowWindow()
    {
        if (_window == null) return;
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void BuildTray()
    {
        var menu = new ContextMenu();
        var enabled = new MenuItem { Header = "Etkin", IsCheckable = true, IsChecked = Settings.Current.Enabled };
        enabled.Click += (_, _) => { Settings.Current.Enabled = enabled.IsChecked; Settings.Save(); };
        _enabledItem = enabled;
        menu.Opened += (_, _) => enabled.IsChecked = Settings.Current.Enabled;
        var open = new MenuItem { Header = "Ayarları aç" };
        open.Click += (_, _) => ShowWindow();
        var show = new MenuItem { Header = "Alanları göster (2 sn)" };
        show.Click += (_, _) => Views.ZoneOverlay.ShowAll();
        var startup = new MenuItem { Header = "Windows açılışında başlat", IsCheckable = true, IsChecked = Settings.Current.StartWithWindows };
        startup.Click += (_, _) => { Settings.Current.StartWithWindows = startup.IsChecked; Settings.Save(); Settings.ApplyStartWithWindows(); };
        var exit = new MenuItem { Header = "Çıkış" };
        exit.Click += (_, _) => ExitApp();
        foreach (var i in new Control[] { enabled, open, show, new Separator(), startup, new Separator(), exit }) menu.Items.Add(i);

        _tray = new TaskbarIcon { ToolTipText = "EkranBölücü", ContextMenu = menu, Icon = MakeIcon() };
        _tray.TrayMouseDoubleClick += (_, _) => ShowWindow();
    }

    private static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            using var b = new SolidBrush(Color.FromArgb(0, 120, 212));
            g.FillRectangle(b, 2, 4, 12, 24);
            g.FillRectangle(b, 17, 4, 13, 11);
            g.FillRectangle(b, 17, 18, 13, 10);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    public void ExitApp()
    {
        Settings.Save();
        _input?.Dispose();
        _top?.Dispose();
        _wm?.Dispose();
        _tray?.Dispose();
        Monitors?.Dispose();
        Shutdown();
    }
}
