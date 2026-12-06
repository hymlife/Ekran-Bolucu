using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using EkranBolucu.Native;
using EkranBolucu.Services;

namespace EkranBolucu.Views;

/// <summary>Seçili düzenlerin alanlarını numaralı kutular olarak kısa süre gösterir.</summary>
public static class ZoneOverlay
{
    public static void ShowAll(int ms = 2000)
    {
        var wins = new List<Window>();
        foreach (var m in App.Monitors.GetMonitors())
        {
            var l = App.Layouts.Resolve(App.Layouts.GetMonitorLayoutId(m.Key));
            if (l == null) continue;
            var cv = new Canvas();
            var w = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                ShowInTaskbar = false, Topmost = true, ShowActivated = false, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.Manual, Left = m.WorkX, Top = m.WorkY, Width = m.WorkW, Height = m.WorkH,
                Content = cv
            };
            w.SourceInitialized += (_, _) => WinPos.Place(w, m.WorkX, m.WorkY, m.WorkW, m.WorkH, true, true);
            w.Loaded += (_, _) =>
            {
                double sx = VisualTreeHelper.GetDpi(w).DpiScaleX;
                int i = 1;
                foreach (var r in LayoutService.ToPixels(l, m))
                {
                    var b = new Border
                    {
                        Width = r.W / sx, Height = r.H / sx, CornerRadius = new CornerRadius(6),
                        Background = new SolidColorBrush(Color.FromArgb(110, 0, 120, 212)),
                        BorderBrush = Brushes.White, BorderThickness = new Thickness(2),
                        Child = new TextBlock { Text = i++.ToString(), FontSize = 48, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    };
                    Canvas.SetLeft(b, (r.X - m.WorkX) / sx); Canvas.SetTop(b, (r.Y - m.WorkY) / sx);
                    cv.Children.Add(b);
                }
            };
            w.Show(); wins.Add(w);
        }
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += (_, _) => { t.Stop(); foreach (var w in wins) w.Close(); };
        t.Start();
    }
}
