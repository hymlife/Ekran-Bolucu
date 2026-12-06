using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using EkranBolucu.Models;

namespace EkranBolucu.Views;

public sealed class SettingsWindow : Window
{
    private static AppSettings S => App.Settings.Current;

    public SettingsWindow()
    {
        Title = "Ayarlar"; Width = 560; Height = 720; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(249, 249, 249));
        var sp = new StackPanel { Margin = new Thickness(24) };
        void Head(string t) => sp.Children.Add(new TextBlock { Text = t, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 14, 0, 6) });
        void Note(string t) => sp.Children.Add(new TextBlock { Text = t, Foreground = System.Windows.Media.Brushes.Gray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        CheckBox Check(string t, bool v, Action<bool> set)
        {
            var c = new CheckBox { Content = t, IsChecked = v, Margin = new Thickness(0, 4, 0, 4) };
            c.Click += (_, _) => { set(c.IsChecked == true); App.Settings.Save(); }; sp.Children.Add(c); return c;
        }
        ComboBox Combo(string label, string[] items, string cur, Action<string> set)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
            row.Children.Add(new TextBlock { Text = label, Width = 260, VerticalAlignment = VerticalAlignment.Center });
            var cb = new ComboBox { Width = 120, ItemsSource = items, SelectedItem = cur };
            cb.SelectionChanged += (_, _) => { if (cb.SelectedItem is string s) { set(s); App.Settings.Save(); } };
            row.Children.Add(cb); sp.Children.Add(row); return cb;
        }

        Head("Genel");
        Check("Alanlar etkin (büyütme ve sürükleme alana uyar)", S.Enabled, v => S.Enabled = v);

        Head("Kısayollar");
        Note("\"Tuş yakala\"ya basın, sonra istediğiniz tuşa, tuş kombinasyonuna veya fare yan tuşuna basın. Esc iptal eder. Aynı tuşa tekrar basınca eylem geri alınır (aç/kapat).");
        var refreshers = new List<Action>();
        foreach (var a in Services.ActionRegistry.All)
        {
            var id = a.Id;
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var lbl = new StackPanel();
            lbl.Children.Add(new TextBlock { Text = a.Label, TextWrapping = TextWrapping.Wrap });
            var cur = new TextBlock { Foreground = System.Windows.Media.Brushes.Gray, FontSize = 12 };
            lbl.Children.Add(cur);
            var cap = new Button { Content = "Tuş yakala", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(8, 0, 4, 0), MinWidth = 120 };
            var clr = new Button { Content = "Temizle", Padding = new Thickness(10, 4, 10, 4) };
            void Refresh() { cur.Text = App.Input.Describe(id); }
            refreshers.Add(Refresh); Refresh();
            cap.Click += (_, _) =>
            {
                cap.Content = "Bir tuşa basın…";
                App.Input.BeginCapture(b =>
                {
                    cap.Content = "Tuş yakala";
                    if (b != null) App.Input.SetBinding(id, b);
                    foreach (var r in refreshers) r();
                });
            };
            clr.Click += (_, _) => { App.Input.ClearBinding(id); foreach (var r in refreshers) r(); };
            Grid.SetColumn(cap, 1); Grid.SetColumn(clr, 2);
            row.Children.Add(lbl); row.Children.Add(cap); row.Children.Add(clr);
            sp.Children.Add(row);
        }
        Closed += (_, _) => App.Input.CancelCapture();
        Combo("Her zaman üstte hangi pencereye uygulansın?", new[] { "Farenin altındaki", "Aktif pencere" },
            S.AotTarget == "Active" ? "Aktif pencere" : "Farenin altındaki", v => S.AotTarget = v == "Aktif pencere" ? "Active" : "UnderMouse");
        Check("Fare tuşu kısayol olarak atanınca tuşun normal işlevini engelle (örn. tarayıcıda geri/ileri)", S.BlockMouseButton, v => S.BlockMouseButton = v);

        Head("Her zaman üstte çerçevesi");
        Check("Üstte sabit pencerenin etrafında renkli çerçeve göster", S.BorderEnabled, v => S.BorderEnabled = v);
        var colors = new Dictionary<string, string> { ["Mavi"] = "#FF0078D4", ["Kırmızı"] = "#FFE81123", ["Yeşil"] = "#FF10B050", ["Turuncu"] = "#FFFF8C00", ["Mor"] = "#FF8E44AD", ["Sarı"] = "#FFFFD400" };
        string curColor = colors.FirstOrDefault(kv => kv.Value == S.BorderColor).Key ?? "Mavi";
        Combo("Çerçeve rengi:", colors.Keys.ToArray(), curColor, v => S.BorderColor = colors[v]);
        Combo("Çerçeve kalınlığı (px):", new[] { "1", "2", "3", "4", "6", "8" }, S.BorderThickness.ToString(), v => S.BorderThickness = int.Parse(v));

        Head("Sürükle-bırak yerleştirme");
        string[] keys = { "Shift", "Ctrl", "Alt" };
        Combo("Alanları göstermek için basılı tut:", keys, S.DragTriggerKey, v => S.DragTriggerKey = v);
        Combo("Birden fazla alana yaymak için ek tuş:", keys, S.SpanKey, v => S.SpanKey = v);
        Check("Alandan sürüklenince eski boyutuna dön", S.RestoreOnDragOut, v => S.RestoreOnDragOut = v);

        Head("Hariç tutulan programlar");
        Note("Her satıra bir exe adı yazın (örn. game.exe). Bu programlar etkilenmez.");
        var tb = new TextBox { AcceptsReturn = true, Height = 90, Text = string.Join("\r\n", S.ExcludedProcesses), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        tb.LostFocus += (_, _) =>
        {
            S.ExcludedProcesses = tb.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            App.Settings.Save();
        };
        sp.Children.Add(tb);

        Head("Deneysel: alan içinde tam ekran");
        Note("Tarayıcıda video tam ekran yapılınca pencere tüm monitör yerine bulunduğu alanı kaplar. Çalışmazsa bildirim gelir.");
        Check("Alan içinde tam ekranı etkinleştir", S.FullscreenInZone, v => S.FullscreenInZone = v);
        Note("Uygulanacak programlar (her satıra bir exe):");
        var fb = new TextBox { AcceptsReturn = true, Height = 90, Text = string.Join(Environment.NewLine, S.FullscreenProcesses), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        fb.LostFocus += (_, _) =>
        {
            S.FullscreenProcesses = fb.Text.Split((char[])new[] { (char)13, (char)10 }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            App.Settings.Save();
        };
        sp.Children.Add(fb);

        Head("Yönetici pencereleri");
        Note("Yönetici olarak çalışan pencereler, normal yetkideki uygulama tarafından taşınamaz (Windows kısıtı). Bu pencereleri de yönetmek için EkranBölücü'yü yönetici olarak başlatın.");
        Check("Açılışta her zaman yönetici olarak başlat (UAC sorar)", S.StartAsAdmin, v => S.StartAsAdmin = v);
        var btn = new Button { Content = "Şimdi yönetici olarak yeniden başlat", Padding = new Thickness(12, 6, 12, 6), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
        btn.Click += (_, _) => App.RestartAsAdmin();
        sp.Children.Add(btn);

        Content = new ScrollViewer { Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
