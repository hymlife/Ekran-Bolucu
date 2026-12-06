namespace EkranBolucu.Models;

public sealed class AppSettings
{
    public bool Enabled { get; set; } = true;
    public bool StartWithWindows { get; set; }
    /// <summary>Monitör anahtarı (cihaz kimliği + çözünürlük) → seçili düzen kimliği.</summary>
    public Dictionary<string, string> MonitorLayouts { get; set; } = new();
    /// <summary>Şablon ayarları (sütun sayısı vb.).</summary>
    public Dictionary<string, int> TemplateParams { get; set; } = new();
    public string DragTriggerKey { get; set; } = "Shift";
    public string SpanKey { get; set; } = "Ctrl";
    public bool RestoreOnDragOut { get; set; } = true;
    public List<string> ExcludedProcesses { get; set; } = new();
    public bool FullscreenInZone { get; set; } = true;
    public List<string> FullscreenProcesses { get; set; } = new() { "chrome.exe", "msedge.exe", "firefox.exe", "brave.exe", "opera.exe", "vivaldi.exe" };
    public List<HotkeyBinding> Bindings { get; set; } = new();
    /// <summary>"UnderMouse" veya "Active"</summary>
    public string AotTarget { get; set; } = "UnderMouse";
    public bool BlockMouseButton { get; set; } = true;
    public bool BorderEnabled { get; set; } = true;
    public string BorderColor { get; set; } = "#FF0078D4";
    public int BorderThickness { get; set; } = 3;
    public bool StartAsAdmin { get; set; }
    public string? LastSelectedMonitorKey { get; set; }
}
