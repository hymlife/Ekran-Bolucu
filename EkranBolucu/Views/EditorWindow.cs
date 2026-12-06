using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using EkranBolucu.Models;
using EkranBolucu.Native;

namespace EkranBolucu.Views;

/// <summary>Seçili monitörün çalışma alanını kaplayan yarı saydam düzen editörü.</summary>
public sealed class EditorWindow : Window
{
    private const double Eps = 1e-6, MinSize = 0.03, Tol = 6;
    private readonly MonitorModel _m;
    private readonly LayoutDef _l;
    private readonly Canvas _canvas = new() { Background = Brushes.Transparent, ClipToBounds = true };
    private readonly TextBox _name = new() { Width = 170, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly TextBox _spacing = new() { Width = 40, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly RadioButton _gridMode = new() { Content = "Kılavuz", GroupName = "mode", Margin = new Thickness(0, 0, 8, 0) };
    private readonly RadioButton _freeMode = new() { Content = "Serbest (tuval)", GroupName = "mode" };
    private readonly Button _merge = new() { Content = "Birleştir" };
    private readonly Button _add = new() { Content = "Alan ekle" };
    private readonly Button _del = new() { Content = "Sil" };
    private readonly TextBlock _hint = new() { Foreground = Brushes.DimGray, FontSize = 12, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap };
    private readonly HashSet<int> _sel = new();

    private enum Drag { None, Divider, Move, Resize }
    private Drag _drag;
    private bool _dVert; private double _dOld; private List<ZoneRect> _orig = new(); private List<int> _dIdx = new();
    private int _dZone; private Point _dOffset; private double _ax, _ay; // resize anchor
    private Point? _hover;

    public LayoutDef? Result { get; private set; }

    public EditorWindow(MonitorModel m, LayoutDef layout)
    {
        _m = m; _l = layout.Clone();
        WindowStyle = WindowStyle.None; AllowsTransparency = true; ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = m.WorkX; Top = m.WorkY; Width = m.WorkW; Height = m.WorkH;

        var root = new Grid { Background = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)) };
        root.Children.Add(_canvas);

        _name.Text = _l.Name; _spacing.Text = _l.Spacing.ToString();
        _gridMode.IsChecked = !_l.IsFreeForm; _freeMode.IsChecked = _l.IsFreeForm;
        var save = new Button { Content = "Kaydet", Padding = new Thickness(14, 4, 14, 4), Background = new SolidColorBrush(Color.FromRgb(0, 120, 212)), Foreground = Brushes.White };
        var cancel = new Button { Content = "İptal", Padding = new Thickness(14, 4, 14, 4) };
        foreach (var b in new[] { _merge, _add, _del }) b.Padding = new Thickness(10, 4, 10, 4);

        var bar = new StackPanel { Orientation = Orientation.Horizontal };
        void Add(UIElement e, double gap = 10) { if (e is FrameworkElement f) f.Margin = new Thickness(0, 0, gap, 0); bar.Children.Add(e); }
        Add(new TextBlock { Text = "Ad:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }, 6);
        Add(_name, 16); Add(_gridMode, 0); Add(_freeMode, 16);
        Add(_merge, 6); Add(_add, 6); Add(_del, 16);
        Add(new TextBlock { Text = "Boşluk (px):", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }, 6);
        Add(_spacing, 20); Add(save, 6); Add(cancel, 0);

        var panel = new StackPanel(); panel.Children.Add(bar); panel.Children.Add(_hint);
        var card = new Border
        {
            Child = panel, Background = Brushes.White, CornerRadius = new CornerRadius(8), Padding = new Thickness(14),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 24, 0, 0), MaxWidth = 900,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 16, Opacity = 0.4, ShadowDepth = 2 }
        };
        root.Children.Add(card);
        Content = root;

        _gridMode.Checked += (_, _) => { _l.IsFreeForm = false; _sel.Clear(); UpdateUi(); Redraw(); };
        _freeMode.Checked += (_, _) => { _l.IsFreeForm = true; _sel.Clear(); UpdateUi(); Redraw(); };
        _merge.Click += (_, _) => Merge();
        _add.Click += (_, _) => { _l.Zones.Add(new ZoneRect(0.35, 0.35, 0.3, 0.3)); _sel.Clear(); _sel.Add(_l.Zones.Count - 1); Redraw(); };
        _del.Click += (_, _) => DeleteSelected();
        save.Click += (_, _) => Save();
        cancel.Click += (_, _) => { DialogResult = false; };

        if (_l.Zones.Count == 0) _l.Zones.Add(new ZoneRect(0, 0, 1, 1));
        _canvas.MouseLeftButtonDown += OnDown; _canvas.MouseMove += OnMove; _canvas.MouseLeftButtonUp += OnUp;
        _canvas.MouseLeave += (_, _) => { _hover = null; Redraw(); };
        _canvas.SizeChanged += (_, _) => Redraw();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) DialogResult = false;
            else if (e.Key == Key.Delete) DeleteSelected();
        };
        SourceInitialized += (_, _) => WinPos.Place(this, m.WorkX, m.WorkY, m.WorkW, m.WorkH);
        ContentRendered += (_, _) => { WinPos.Place(this, m.WorkX, m.WorkY, m.WorkW, m.WorkH); Activate(); };
        UpdateUi();
    }

    private void UpdateUi()
    {
        bool free = _l.IsFreeForm;
        _merge.Visibility = free ? Visibility.Collapsed : Visibility.Visible;
        _add.Visibility = free ? Visibility.Visible : Visibility.Collapsed;
        _del.Visibility = free ? Visibility.Visible : Visibility.Collapsed;
        _hint.Text = free
            ? "Alan ekle'ye basın • sürükleyerek taşıyın • köşelerinden boyutlandırın • Delete ile silin • Alanlar üst üste gelebilir. Esc: iptal"
            : "Tıkla: yatay böl • Shift+tıkla: dikey böl • Ayırıcı çizgiyi sürükle: boyutlandır • Ctrl+tıkla: alan seç, sonra Birleştir. Esc: iptal";
    }

    // ---------- Çizim ----------
    private void Redraw()
    {
        _canvas.Children.Clear();
        double W = _canvas.ActualWidth, H = _canvas.ActualHeight;
        if (W < 5 || H < 5) return;
        for (int i = 0; i < _l.Zones.Count; i++)
        {
            var z = _l.Zones[i]; bool sel = _sel.Contains(i);
            var tb = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            tb.Children.Add(new TextBlock { Text = (i + 1).ToString(), FontSize = 40, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center });
            tb.Children.Add(new TextBlock { Text = $"{Math.Round(z.W * _m.WorkW)} × {Math.Round(z.H * _m.WorkH)} px", FontSize = 13, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center });
            var b = new Border
            {
                Width = Math.Max(1, z.W * W), Height = Math.Max(1, z.H * H), Child = tb, IsHitTestVisible = false,
                Background = new SolidColorBrush(sel ? Color.FromArgb(170, 0, 120, 212) : Color.FromArgb(80, 120, 180, 255)),
                BorderBrush = sel ? Brushes.White : new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
                BorderThickness = new Thickness(sel ? 3 : 2)
            };
            Canvas.SetLeft(b, z.X * W); Canvas.SetTop(b, z.Y * H);
            _canvas.Children.Add(b);
        }
        if (_l.IsFreeForm && _sel.Count == 1)
        {
            var z = _l.Zones[_sel.First()];
            foreach (var (cx, cy) in Corners(z))
            {
                var h = new Rectangle { Width = 12, Height = 12, Fill = Brushes.White, Stroke = new SolidColorBrush(Color.FromRgb(0, 120, 212)), StrokeThickness = 2, IsHitTestVisible = false };
                Canvas.SetLeft(h, cx * W - 6); Canvas.SetTop(h, cy * H - 6); _canvas.Children.Add(h);
            }
        }
        if (!_l.IsFreeForm && _drag == Drag.None && _hover is Point p && FindDivider(p) == null)
        {
            int hi = HitZone(p);
            if (hi >= 0)
            {
                var z = _l.Zones[hi];
                bool vert = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
                var ln = new Line { Stroke = Brushes.Yellow, StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 4, 3 }, IsHitTestVisible = false };
                if (vert) { ln.X1 = ln.X2 = p.X; ln.Y1 = z.Y * H; ln.Y2 = z.Bottom * H; }
                else { ln.Y1 = ln.Y2 = p.Y; ln.X1 = z.X * W; ln.X2 = z.Right * W; }
                _canvas.Children.Add(ln);
            }
        }
    }

    private static IEnumerable<(double, double)> Corners(ZoneRect z)
    {
        yield return (z.X, z.Y); yield return (z.Right, z.Y); yield return (z.X, z.Bottom); yield return (z.Right, z.Bottom);
    }

    // ---------- Fare ----------
    private (double nx, double ny) Norm(Point p) => (p.X / _canvas.ActualWidth, p.Y / _canvas.ActualHeight);

    private int HitZone(Point p)
    {
        var (nx, ny) = Norm(p);
        for (int i = _l.Zones.Count - 1; i >= 0; i--)
        {
            var z = _l.Zones[i];
            if (nx >= z.X && nx <= z.Right && ny >= z.Y && ny <= z.Bottom) return i;
        }
        return -1;
    }

    private void OnDown(object s, MouseButtonEventArgs e)
    {
        var p = e.GetPosition(_canvas); var (nx, ny) = Norm(p);
        if (!_l.IsFreeForm)
        {
            var d = FindDivider(p);
            if (d != null)
            {
                _drag = Drag.Divider; _dVert = d.Value.vert; _dOld = d.Value.coord; _dIdx = d.Value.idx;
                _orig = _l.Zones.Select(z => z.Clone()).ToList(); _canvas.CaptureMouse(); return;
            }
            int i = HitZone(p); if (i < 0) return;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { if (!_sel.Remove(i)) _sel.Add(i); Redraw(); return; }
            Split(i, nx, ny, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
            _sel.Clear(); Redraw();
        }
        else
        {
            if (_sel.Count == 1)
            {
                var z = _l.Zones[_sel.First()]; int ci = 0;
                foreach (var (cx, cy) in Corners(z))
                {
                    if (Math.Abs(cx * _canvas.ActualWidth - p.X) < 10 && Math.Abs(cy * _canvas.ActualHeight - p.Y) < 10)
                    {
                        var opp = Corners(z).ToArray()[3 - ci];
                        _ax = opp.Item1; _ay = opp.Item2; _dZone = _sel.First(); _drag = Drag.Resize; _canvas.CaptureMouse(); return;
                    }
                    ci++;
                }
            }
            int i = HitZone(p); _sel.Clear();
            if (i >= 0)
            {
                _sel.Add(i); _dZone = i; var z = _l.Zones[i]; _dOffset = new Point(nx - z.X, ny - z.Y); _drag = Drag.Move; _canvas.CaptureMouse();
            }
            Redraw();
        }
    }

    private void OnMove(object s, MouseEventArgs e)
    {
        var p = e.GetPosition(_canvas); var (nx, ny) = Norm(p); _hover = p;
        switch (_drag)
        {
            case Drag.Divider: DragDivider(_dVert ? nx : ny); Redraw(); return;
            case Drag.Move:
            {
                var z = _l.Zones[_dZone];
                z.X = Math.Clamp(nx - _dOffset.X, 0, 1 - z.W); z.Y = Math.Clamp(ny - _dOffset.Y, 0, 1 - z.H); Redraw(); return;
            }
            case Drag.Resize:
            {
                var z = _l.Zones[_dZone]; nx = Math.Clamp(nx, 0, 1); ny = Math.Clamp(ny, 0, 1);
                double x0 = Math.Min(_ax, nx), x1 = Math.Max(_ax, nx), y0 = Math.Min(_ay, ny), y1 = Math.Max(_ay, ny);
                if (x1 - x0 < MinSize) { if (nx < _ax) x0 = x1 - MinSize; else x1 = x0 + MinSize; }
                if (y1 - y0 < MinSize) { if (ny < _ay) y0 = y1 - MinSize; else y1 = y0 + MinSize; }
                z.X = Math.Max(0, x0); z.Y = Math.Max(0, y0); z.W = Math.Min(1, x1) - z.X; z.H = Math.Min(1, y1) - z.Y; Redraw(); return;
            }
        }
        // Boştayken imleç
        if (!_l.IsFreeForm)
        {
            var d = FindDivider(p);
            Cursor = d == null ? Cursors.Cross : (d.Value.vert ? Cursors.SizeWE : Cursors.SizeNS);
            Redraw();
        }
        else Cursor = HitZone(p) >= 0 ? Cursors.SizeAll : Cursors.Arrow;
    }

    private void OnUp(object s, MouseButtonEventArgs e)
    {
        if (_drag != Drag.None) { _drag = Drag.None; _canvas.ReleaseMouseCapture(); Redraw(); }
    }

    // ---------- Kılavuz modu işlemleri ----------
    private static double St(ZoneRect z, bool v) => v ? z.X : z.Y;
    private static double En(ZoneRect z, bool v) => v ? z.Right : z.Bottom;
    private static void SetSE(ZoneRect z, bool v, double st, double en)
    { if (v) { z.X = st; z.W = en - st; } else { z.Y = st; z.H = en - st; } }

    private void Split(int i, double nx, double ny, bool vertical)
    {
        var z = _l.Zones[i];
        double c = vertical ? nx : ny, st = St(z, vertical), en = En(z, vertical);
        if (en - st < MinSize * 2) return;
        c = Math.Clamp(c, st + MinSize, en - MinSize);
        var a = z.Clone(); var b = z.Clone();
        SetSE(a, vertical, st, c); SetSE(b, vertical, c, en);
        _l.Zones[i] = a; _l.Zones.Insert(i + 1, b);
    }

    private (bool vert, double coord, List<int> idx)? FindDivider(Point p)
    {
        double W = _canvas.ActualWidth, H = _canvas.ActualHeight;
        for (int i = 0; i < _l.Zones.Count; i++)
        {
            var z = _l.Zones[i];
            foreach (bool vert in new[] { true, false })
            {
                double len = vert ? W : H, other = vert ? H : W;
                double pc = vert ? p.X : p.Y, po = vert ? p.Y : p.X;
                double s0 = vert ? z.Y : z.X, s1 = vert ? z.Bottom : z.Right;
                if (po < s0 * other || po > s1 * other) continue;
                foreach (double coord in new[] { St(z, vert), En(z, vert) })
                {
                    if (coord < Eps || coord > 1 - Eps) continue;
                    if (Math.Abs(coord * len - pc) < Tol) return (vert, coord, Collect(vert, coord, i));
                }
            }
        }
        return null;
    }

    // Aynı çizgi üzerinde, kesintisiz bağlı kenarlara sahip alanlar
    private List<int> Collect(bool vert, double coord, int start)
    {
        var inc = new List<int> { start };
        bool Touches(ZoneRect z) => Math.Abs(St(z, vert) - coord) < Eps || Math.Abs(En(z, vert) - coord) < Eps;
        double S0(ZoneRect z) => vert ? z.Y : z.X; double S1(ZoneRect z) => vert ? z.Bottom : z.Right;
        bool grew = true;
        while (grew)
        {
            grew = false;
            for (int j = 0; j < _l.Zones.Count; j++)
            {
                if (inc.Contains(j) || !Touches(_l.Zones[j])) continue;
                var zj = _l.Zones[j];
                if (inc.Any(k => Math.Min(S1(_l.Zones[k]), S1(zj)) - Math.Max(S0(_l.Zones[k]), S0(zj)) > Eps)) { inc.Add(j); grew = true; }
            }
        }
        return inc;
    }

    private void DragDivider(double c)
    {
        double lo = 0, hi = 1;
        foreach (int i in _dIdx)
        {
            var o = _orig[i];
            if (Math.Abs(En(o, _dVert) - _dOld) < Eps) lo = Math.Max(lo, St(o, _dVert) + MinSize);
            else hi = Math.Min(hi, En(o, _dVert) - MinSize);
        }
        if (lo > hi) return;
        c = Math.Clamp(c, lo, hi);
        foreach (int i in _dIdx)
        {
            var o = _orig[i]; var z = _l.Zones[i];
            if (Math.Abs(En(o, _dVert) - _dOld) < Eps) SetSE(z, _dVert, St(o, _dVert), c);
            else SetSE(z, _dVert, c, En(o, _dVert));
        }
    }

    private void Merge()
    {
        if (_sel.Count < 2) { _hint.Text = "Birleştirmek için Ctrl+tıklayarak en az iki alan seçin."; return; }
        var zs = _sel.Select(i => _l.Zones[i]).ToList();
        double x0 = zs.Min(z => z.X), y0 = zs.Min(z => z.Y), x1 = zs.Max(z => z.Right), y1 = zs.Max(z => z.Bottom);
        double area = zs.Sum(z => z.W * z.H);
        if (Math.Abs(area - (x1 - x0) * (y1 - y0)) > 1e-4) { _hint.Text = "Seçilen alanlar birleşince dikdörtgen oluşturmuyor."; return; }
        int first = _sel.Min();
        foreach (int i in _sel.OrderByDescending(i => i)) _l.Zones.RemoveAt(i);
        _l.Zones.Insert(first, new ZoneRect(x0, y0, x1 - x0, y1 - y0));
        _sel.Clear(); UpdateUi(); Redraw();
    }

    private void DeleteSelected()
    {
        if (!_l.IsFreeForm) return;
        foreach (int i in _sel.OrderByDescending(i => i)) _l.Zones.RemoveAt(i);
        _sel.Clear(); Redraw();
    }

    private void Save()
    {
        if (_l.Zones.Count == 0) { _hint.Text = "En az bir alan olmalı."; return; }
        _l.Name = string.IsNullOrWhiteSpace(_name.Text) ? "Özel düzen" : _name.Text.Trim();
        _l.Spacing = int.TryParse(_spacing.Text, out int sp) ? Math.Clamp(sp, 0, 100) : 0;
        if (!_l.IsFreeForm) _l.Zones = _l.Zones.OrderBy(z => Math.Round(z.Y, 3)).ThenBy(z => z.X).ToList();
        Result = _l; DialogResult = true;
    }
}
