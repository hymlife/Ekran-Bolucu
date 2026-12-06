namespace EkranBolucu.Services;

public sealed record ActionDef(string Id, string Label, Action Run);

/// <summary>Kısayollara atanabilen eylemler. Yeni eylem eklemek için listeye bir satır eklemek yeterli.</summary>
public static class ActionRegistry
{
    public static readonly ActionDef[] All =
    {
        new("aot", "Her zaman üstte (aç/kapat)", () => App.Topmost.Toggle()),
        new("snap", "Farenin altındaki pencereyi alana oturt", () => App.WindowMgr.SnapUnderCursor()),
        new("showZones", "Alanları göster (2 sn)", () => Views.ZoneOverlay.ShowAll()),
        new("toggleApp", "EkranBölücü'yü aç/kapat (alan davranışı)", () => App.ToggleEnabled()),
        new("openUi", "Ayarları aç", () => App.ShowMainWindow()),
    };

    public static void Run(string id)
    {
        var a = All.FirstOrDefault(x => x.Id == id);
        try { a?.Run(); } catch { }
    }
}
