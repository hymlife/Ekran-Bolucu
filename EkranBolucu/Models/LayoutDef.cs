using System.Text.Json.Serialization;

namespace EkranBolucu.Models;

/// <summary>Çalışma alanına (görev çubuğu hariç) göre 0..1 normalize edilmiş dikdörtgen.</summary>
public sealed class ZoneRect
{
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    [JsonIgnore] public double Right => X + W;
    [JsonIgnore] public double Bottom => Y + H;
    public ZoneRect() { }
    public ZoneRect(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; }
    public ZoneRect Clone() => new(X, Y, W, H);
}

public sealed class LayoutDef
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Özel düzen";
    public bool IsFreeForm { get; set; }
    public int Spacing { get; set; }
    public List<ZoneRect> Zones { get; set; } = new();

    public LayoutDef Clone() => new()
    {
        Id = Id, Name = Name, IsFreeForm = IsFreeForm, Spacing = Spacing,
        Zones = Zones.Select(z => z.Clone()).ToList()
    };
}
