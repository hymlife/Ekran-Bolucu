using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EkranBolucu.Models;
using EkranBolucu.Services;

namespace EkranBolucu;

public partial class MainWindow : Window
{
    private List<MonitorModel> _monitors = new();
    private string? _selectedKey;

    public MainWindow()
    {
        InitializeComponent();
        _selectedKey = App.Settings.Current.LastSelectedMonitorKey;
        App.Monitors.MonitorsChanged += () => Dispatcher.Invoke(Refresh);
        Refresh();
    }

    protected override void OnClosing(CancelEventArgs e)
    {   // Kapatınca tepsiye küçül
        e.Cancel = true;
        Hide();
    }

    private void Refresh()
    {
        _monitors = App.Monitors.GetMonitors();
        if (_monitors.Count == 0) return;
        if (_monitors.All(m => m.Key != _selectedKey))
            _selectedKey = (_monitors.FirstOrDefault(m => m.IsPrimary) ?? _monitors[0]).Key;
        CountText.Text = $"{_monitors.Count} monitör bağlı";
        DrawMap();
        UpdateDetail();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        try { new Views.SettingsWindow { Owner = this }.ShowDialog(); }
        catch (Exception ex)
        {
            EkranBolucu.Services.WindowManager.Log("Ayarlar penceresi hatası: " + ex);
            MessageBox.Show("Ayarlar açılamadı:" + Environment.NewLine + ex.Message, "EkranBölücü", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void MapCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawMap();

    private void DrawMap()
    {
        MapCanvas.Children.Clear();
        if (_monitors.Count == 0 || MapCanvas.ActualWidth < 10) return;

        double minX = _monitors.Min(m => m.X), minY = _monitors.Min(m => m.Y);
        double maxX = _monitors.Max(m => m.X + m.Width), maxY = _monitors.Max(m => m.Y + m.Height);
        double pad = 30;
        double scale = Math.Min((MapCanvas.ActualWidth - 2 * pad) / (maxX - minX),
                                (MapCanvas.ActualHeight - 2 * pad) / (maxY - minY));
        double offX = (MapCanvas.ActualWidth - (maxX - minX) * scale) / 2;
        double offY = (MapCanvas.ActualHeight - (maxY - minY) * scale) / 2;
        const double gap = 2;

        foreach (var m in _monitors)
        {
            bool sel = m.Key == _selectedKey;
            var fg = sel ? Brushes.White : Brushes.Black;
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            panel.Children.Add(new TextBlock { Text = m.Number.ToString(), FontSize = 26, Foreground = fg, HorizontalAlignment = HorizontalAlignment.Center });
            panel.Children.Add(new TextBlock { Text = $"{m.Width} × {m.Height}", FontSize = 11, Foreground = fg, HorizontalAlignment = HorizontalAlignment.Center });
            panel.Children.Add(new TextBlock { Text = $"%{m.ScalePercent}", FontSize = 11, Foreground = fg, HorizontalAlignment = HorizontalAlignment.Center });

            var box = new Border
            {
                Width = m.Width * scale - gap, Height = m.Height * scale - gap,
                Background = sel ? new SolidColorBrush(Color.FromRgb(0, 120, 212)) : new SolidColorBrush(Color.FromRgb(219, 219, 219)),
                BorderBrush = sel ? Brushes.Black : Brushes.Transparent, BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(4), Child = panel, Cursor = Cursors.Hand, Tag = m.Key
            };
            box.MouseLeftButtonDown += (_, _) => { _selectedKey = m.Key; App.Settings.Current.LastSelectedMonitorKey = m.Key; App.Settings.Save(); DrawMap(); UpdateDetail(); };
            Canvas.SetLeft(box, offX + (m.X - minX) * scale);
            Canvas.SetTop(box, offY + (m.Y - minY) * scale);
            MapCanvas.Children.Add(box);
        }
    }

    private MonitorModel? Selected => _monitors.FirstOrDefault(x => x.Key == _selectedKey);

    private void UpdateDetail()
    {
        DetailHost.Children.Clear();
        var m = Selected; if (m == null) return;
        string current = App.Layouts.GetMonitorLayoutId(m.Key);

        DetailHost.Children.Add(new TextBlock { Text = $"Monitör {m.Number}" + (m.IsPrimary ? " (ana ekran)" : ""), FontSize = 18, FontWeight = FontWeights.SemiBold });
        DetailHost.Children.Add(new TextBlock { Text = $"{m.Width} × {m.Height}  •  %{m.ScalePercent}  •  {m.FriendlyName}", Foreground = Brushes.Gray, Margin = new Thickness(0, 2, 0, 12) });

        DetailHost.Children.Add(Heading("Şablonlar"));
        var wp = new WrapPanel();
        wp.Children.Add(MakeCard(m, "Düzen yok", new(), current == LayoutService.None, () => Apply(m, LayoutService.None)));
        foreach (var t in LayoutService.Templates)
        {
            var tt = t; string id = App.Layouts.BuildTemplateId(tt);
            var def = App.Layouts.Resolve(id)!;
            bool sel = current.StartsWith($"tpl:{tt.Key}");
            var card = MakeCard(m, tt.Name, def.Zones, sel, () => Apply(m, App.Layouts.BuildTemplateId(tt)),
                onEdit: () => Edit(m, def, copyName: tt.Name + " (özel)"),
                footer: tt.Params.Length == 0 ? null : Steppers(m, tt));
            wp.Children.Add(card);
        }
        DetailHost.Children.Add(wp);

        DetailHost.Children.Add(Heading("Özel"));
        var cp = new WrapPanel();
        foreach (var c in App.Layouts.Custom.ToList())
        {
            var cc = c;
            cp.Children.Add(MakeCard(m, cc.Name, cc.Zones, current == "custom:" + cc.Id, () => Apply(m, "custom:" + cc.Id),
                onEdit: () => Edit(m, cc, null),
                onCopy: () => { var n = cc.Clone(); n.Id = Guid.NewGuid().ToString("N"); n.Name += " (kopya)"; App.Layouts.Upsert(n); UpdateDetail(); },
                onDelete: () =>
                {
                    if (MessageBox.Show($"\"{cc.Name}\" silinsin mi?", "EkranBölücü", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    { App.Layouts.Delete(cc.Id); UpdateDetail(); }
                }));
        }
        var nb = new Button
        {
            Content = "＋  Yeni düzen oluştur", Padding = new Thickness(16, 8, 16, 8), Margin = new Thickness(0, 8, 8, 8), Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Color.FromRgb(0, 120, 212)), Foreground = Brushes.White, BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Top
        };
        nb.Click += (_, _) => Edit(m, new LayoutDef { Name = $"Özel düzen {App.Layouts.Custom.Count + 1}", Zones = { new ZoneRect(0, 0, 1, 1) } }, null);
        cp.Children.Add(nb);
        DetailHost.Children.Add(cp);
    }

    private static TextBlock Heading(string t) => new() { Text = t, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 8) };

    private void Apply(MonitorModel m, string id) { App.Layouts.SetMonitorLayout(m.Key, id); UpdateDetail(); }

    /// <summary>Editörü açar. copyName verilirse (şablon) yeni özel düzen olarak kopyalanır.</summary>
    private void Edit(MonitorModel m, LayoutDef src, string? copyName)
    {
        var work = src.Clone();
        bool isNew = copyName != null || App.Layouts.Custom.All(c => c.Id != src.Id);
        if (copyName != null) { work.Id = Guid.NewGuid().ToString("N"); work.Name = copyName; }
        var ed = new Views.EditorWindow(m, work);
        if (ed.ShowDialog() == true && ed.Result != null)
        {
            App.Layouts.Upsert(ed.Result);
            if (isNew) App.Layouts.SetMonitorLayout(m.Key, "custom:" + ed.Result.Id);
        }
        UpdateDetail();
    }

    private UIElement Steppers(MonitorModel m, TemplateDef t)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        foreach (var p in t.Params)
        {
            var pp = p;
            var val = new TextBlock { Text = App.Layouts.GetParam(pp).ToString(), Width = 20, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            void Step(int d)
            {
                App.Settings.Current.TemplateParams[pp.Key] = Math.Clamp(App.Layouts.GetParam(pp) + d, pp.Min, pp.Max);
                App.Settings.Save();
                if (App.Layouts.GetMonitorLayoutId(m.Key).StartsWith($"tpl:{t.Key}"))
                    App.Layouts.SetMonitorLayout(m.Key, App.Layouts.BuildTemplateId(t));
                UpdateDetail();
            }
            var minus = SmallBtn("−", () => Step(-1)); var plus = SmallBtn("+", () => Step(1));
            sp.Children.Add(new TextBlock { Text = pp.Label + ":", Foreground = Brushes.Gray, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
            sp.Children.Add(minus); sp.Children.Add(val); sp.Children.Add(plus);
            sp.Children.Add(new Border { Width = 10 });
        }
        return sp;
    }

    private static Button SmallBtn(string text, Action a)
    {
        var b = new Button { Content = text, Width = 22, Height = 22, Padding = new Thickness(0), Cursor = Cursors.Hand };
        b.Click += (_, _) => a(); return b;
    }

    private static Button IconBtn(string glyph, string tip, Action a)
    {
        var b = new Button
        {
            Content = glyph, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 13, ToolTip = tip,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(5), Cursor = Cursors.Hand
        };
        b.Click += (_, _) => a(); return b;
    }

    private Border MakeCard(MonitorModel m, string title, List<ZoneRect> zones, bool selected, Action onClick,
        Action? onEdit = null, Action? onCopy = null, Action? onDelete = null, UIElement? footer = null)
    {
        const double pw = 180;
        double ph = Math.Clamp(pw * m.Height / m.Width, 50, 110);
        var head = new DockPanel { LastChildFill = true };
        var icons = new StackPanel { Orientation = Orientation.Horizontal };
        if (onEdit != null) icons.Children.Add(IconBtn("", "Düzenle", onEdit));
        if (onCopy != null) icons.Children.Add(IconBtn("", "Kopyala", onCopy));
        if (onDelete != null) icons.Children.Add(IconBtn("", "Sil", onDelete));
        DockPanel.SetDock(icons, Dock.Right);
        head.Children.Add(icons);
        head.Children.Add(new TextBlock
        {
            Text = title, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis, Foreground = selected ? new SolidColorBrush(Color.FromRgb(0, 120, 212)) : Brushes.Black
        });

        var pv = new Canvas { Width = pw, Height = ph, Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)), Margin = new Thickness(0, 8, 0, 0) };
        foreach (var z in zones)
        {
            var r = new Border
            {
                Width = Math.Max(1, z.W * pw - 2), Height = Math.Max(1, z.H * ph - 2),
                Background = new SolidColorBrush(selected ? Color.FromRgb(190, 220, 245) : Color.FromRgb(221, 221, 221)),
                Opacity = zones.Count > 0 ? 1 : 0
            };
            Canvas.SetLeft(r, z.X * pw + 1); Canvas.SetTop(r, z.Y * ph + 1); pv.Children.Add(r);
        }
        var stack = new StackPanel(); stack.Children.Add(head); stack.Children.Add(pv);
        if (footer != null) stack.Children.Add(footer);
        var card = new Border
        {
            Child = stack, Width = pw + 24, Margin = new Thickness(0, 0, 12, 12), Padding = new Thickness(12), Background = Brushes.White,
            CornerRadius = new CornerRadius(6), Cursor = Cursors.Hand,
            BorderBrush = selected ? new SolidColorBrush(Color.FromRgb(0, 120, 212)) : new SolidColorBrush(Color.FromRgb(225, 225, 225)),
            BorderThickness = new Thickness(selected ? 2 : 1)
        };
        card.MouseLeftButtonDown += (_, _) => onClick();
        return card;
    }
}
