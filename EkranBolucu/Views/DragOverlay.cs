using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EkranBolucu.Models;
using EkranBolucu.Native;
using EkranBolucu.Services;

namespace EkranBolucu.Views;

/// <summary>Sürükleme sırasında tüm monitörlerin alanlarını gösterir; üzerine gelinen alanı vurgular.</summary>
public sealed class DragOverlay
{
    private sealed record Item(string Key, List<Border> Boxes, Window Win);
    private readonly List<Item> _items = new();
    private static readonly Brush Normal = new SolidColorBrush(Color.FromArgb(60, 0, 120, 212));
    private static readonly Brush Hot = new SolidColorBrush(Color.FromArgb(170, 0, 120, 212));
    private bool _shown;

    public DragOverlay(List<MonitorModel> monitors)
    {
        foreach (var m in monitors)
        {
            var l = App.Layouts.Resolve(App.Layouts.GetMonitorLayoutId(m.Key));
            if (l == null) continue;
            var cv = new Canvas(); var boxes = new List<Border>();
            var w = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false,
                Topmost = true, ShowActivated = false, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual,
                Left = m.WorkX, Top = m.WorkY, Width = m.WorkW, Height = m.WorkH, Content = cv
            };
            w.SourceInitialized += (_, _) => WinPos.Place(w, m.WorkX, m.WorkY, m.WorkW, m.WorkH, true, true);
            w.Loaded += (_, _) =>
            {
                double s = VisualTreeHelper.GetDpi(w).DpiScaleX; int i = 1;
                foreach (var r in LayoutService.ToPixels(l, m))
                {
                    var b = new Border
                    {
                        Width = r.W / s, Height = r.H / s, Background = Normal, BorderBrush = Brushes.White, BorderThickness = new Thickness(2),
                        CornerRadius = new CornerRadius(6),
                        Child = new TextBlock { Text = i++.ToString(), FontSize = 40, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    };
                    Canvas.SetLeft(b, (r.X - m.WorkX) / s); Canvas.SetTop(b, (r.Y - m.WorkY) / s);
                    cv.Children.Add(b); boxes.Add(b);
                }
            };
            _items.Add(new Item(m.Key, boxes, w));
        }
    }

    public void Show() { if (_shown) return; _shown = true; foreach (var i in _items) i.Win.Show(); }
    public void Hide() { if (!_shown) return; _shown = false; foreach (var i in _items) i.Win.Hide(); }
    public void Close() { foreach (var i in _items) i.Win.Close(); _items.Clear(); }

    public void Highlight(string key, HashSet<int> idx)
    {
        foreach (var it in _items)
            for (int i = 0; i < it.Boxes.Count; i++)
                it.Boxes[i].Background = it.Key == key && idx.Contains(i) ? Hot : Normal;
    }
}
