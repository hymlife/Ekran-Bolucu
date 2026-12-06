using System.Windows.Input;

namespace EkranBolucu.Models;

public sealed class HotkeyBinding
{
    public string Action { get; set; } = "";
    /// <summary>Ctrl=1, Alt=2, Shift=4, Win=8</summary>
    public int Mods { get; set; }
    public int Vk { get; set; }
    /// <summary>"XButton1" (Geri), "XButton2" (İleri), "Middle" veya null (klavye).</summary>
    public string? Mouse { get; set; }

    public bool SameTrigger(HotkeyBinding o) => Mods == o.Mods && Mouse == o.Mouse && (Mouse != null || Vk == o.Vk);

    public string Display()
    {
        var parts = new List<string>();
        if ((Mods & 1) != 0) parts.Add("Ctrl");
        if ((Mods & 2) != 0) parts.Add("Alt");
        if ((Mods & 4) != 0) parts.Add("Shift");
        if ((Mods & 8) != 0) parts.Add("Win");
        parts.Add(Mouse switch
        {
            "XButton1" => "Fare yan tuşu (Geri)",
            "XButton2" => "Fare yan tuşu (İleri)",
            "Middle" => "Fare orta tuş",
            _ => KeyInterop.KeyFromVirtualKey(Vk).ToString()
        });
        return string.Join(" + ", parts);
    }
}
