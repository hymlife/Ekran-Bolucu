using System.IO;
using System.Text.Json;
using EkranBolucu.Models;

namespace EkranBolucu.Services;

public sealed record TemplateParam(string Key, string Label, int Min, int Max, int Default);
public sealed record TemplateDef(string Key, string Name, TemplateParam[] Params);
public readonly record struct PxRect(int X, int Y, int W, int H);

public sealed class LayoutService
{
    private static readonly string FilePath = Path.Combine(SettingsService.Dir, "layouts.json");
    private static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };
    public const string None = "none";

    public List<LayoutDef> Custom { get; private set; } = new();

    public static readonly TemplateDef[] Templates =
    {
        new("columns", "Sütunlar", new[] { new TemplateParam("columns.count", "Sütun", 2, 8, 3) }),
        new("rows", "Satırlar", new[] { new TemplateParam("rows.count", "Satır", 2, 6, 2) }),
        new("grid", "Kılavuz", new[] { new TemplateParam("grid.rows", "Satır", 1, 5, 2), new TemplateParam("grid.cols", "Sütun", 1, 6, 2) }),
        new("priority", "Öncelik kılavuzu", Array.Empty<TemplateParam>()),
        new("ultrawide", "Geniş ekran (2 + 1 + 2)", Array.Empty<TemplateParam>()),
    };

    public void Load()
    {
        try { if (File.Exists(FilePath)) Custom = JsonSerializer.Deserialize<List<LayoutDef>>(File.ReadAllText(FilePath)) ?? new(); }
        catch { Custom = new(); }
    }

    public void Save()
    {
        try { Directory.CreateDirectory(SettingsService.Dir); File.WriteAllText(FilePath, JsonSerializer.Serialize(Custom, Opt)); }
        catch { }
    }

    public void Upsert(LayoutDef l)
    {
        int i = Custom.FindIndex(c => c.Id == l.Id);
        if (i >= 0) Custom[i] = l; else Custom.Add(l);
        Save();
    }

    public void Delete(string id)
    {
        Custom.RemoveAll(c => c.Id == id);
        var s = App.Settings.Current;
        foreach (var k in s.MonitorLayouts.Where(kv => kv.Value == "custom:" + id).Select(kv => kv.Key).ToList())
            s.MonitorLayouts[k] = None;
        Save(); App.Settings.Save();
    }

    public int GetParam(TemplateParam p) =>
        App.Settings.Current.TemplateParams.TryGetValue(p.Key, out int v) ? Math.Clamp(v, p.Min, p.Max) : p.Default;

    public string BuildTemplateId(TemplateDef t) => t.Key switch
    {
        "columns" or "rows" => $"tpl:{t.Key}:{GetParam(t.Params[0])}",
        "grid" => $"tpl:grid:{GetParam(t.Params[0])}x{GetParam(t.Params[1])}",
        _ => $"tpl:{t.Key}"
    };

    public string GetMonitorLayoutId(string monitorKey) =>
        App.Settings.Current.MonitorLayouts.TryGetValue(monitorKey, out var id) ? id : None;

    public void SetMonitorLayout(string monitorKey, string id)
    {
        App.Settings.Current.MonitorLayouts[monitorKey] = id; App.Settings.Save();
    }

    public LayoutDef? Resolve(string? id)
    {
        if (string.IsNullOrEmpty(id) || id == None) return null;
        if (id.StartsWith("custom:")) return Custom.FirstOrDefault(c => c.Id == id[7..]);
        if (!id.StartsWith("tpl:")) return null;
        var parts = id.Split(':');
        var l = new LayoutDef { Id = id, Name = parts[1] };
        switch (parts[1])
        {
            case "columns": { int n = int.Parse(parts[2]); for (int i = 0; i < n; i++) l.Zones.Add(new(i / (double)n, 0, 1.0 / n, 1)); break; }
            case "rows": { int n = int.Parse(parts[2]); for (int i = 0; i < n; i++) l.Zones.Add(new(0, i / (double)n, 1, 1.0 / n)); break; }
            case "grid":
            {
                var rc = parts[2].Split('x'); int r = int.Parse(rc[0]), c = int.Parse(rc[1]);
                for (int y = 0; y < r; y++) for (int x = 0; x < c; x++) l.Zones.Add(new(x / (double)c, y / (double)r, 1.0 / c, 1.0 / r));
                break;
            }
            case "priority":
                l.Zones.Add(new(0, 0, 0.2, 1)); l.Zones.Add(new(0.2, 0, 0.6, 1)); l.Zones.Add(new(0.8, 0, 0.2, 1)); break;
            case "ultrawide":
                l.Zones.Add(new(0, 0, 0.2, 0.5)); l.Zones.Add(new(0, 0.5, 0.2, 0.5));
                l.Zones.Add(new(0.2, 0, 0.6, 1));
                l.Zones.Add(new(0.8, 0, 0.2, 0.5)); l.Zones.Add(new(0.8, 0.5, 0.2, 0.5)); break;
            default: return null;
        }
        return l;
    }

    /// <summary>Düzeni monitörün çalışma alanında mutlak piksel dikdörtgenlerine çevirir. Komşu kenarlar aynı piksele yuvarlanır.</summary>
    public static List<PxRect> ToPixels(LayoutDef l, MonitorModel m)
    {
        int s = Math.Max(0, l.Spacing), a = s / 2, b = s - a;
        var res = new List<PxRect>();
        foreach (var z in l.Zones)
        {
            int x0 = m.WorkX + (int)Math.Round(z.X * m.WorkW), x1 = m.WorkX + (int)Math.Round(z.Right * m.WorkW);
            int y0 = m.WorkY + (int)Math.Round(z.Y * m.WorkH), y1 = m.WorkY + (int)Math.Round(z.Bottom * m.WorkH);
            res.Add(new PxRect(x0 + a, y0 + a, Math.Max(1, x1 - x0 - s), Math.Max(1, y1 - y0 - s)));
        }
        return res;
    }
}
