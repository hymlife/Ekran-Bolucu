using System.IO;
using System.Text.Json;
using EkranBolucu.Models;
using Microsoft.Win32;

namespace EkranBolucu.Services;

public sealed class SettingsService
{
    public static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EkranBölücü");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");
    private static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public AppSettings Current { get; private set; } = new();

    public void Load()
    {
        try
        {
            if (File.Exists(FilePath))
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch { Current = new(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, Opt));
        }
        catch { /* disk hatası uygulamayı durdurmasın */ }
    }

    public void ApplyStartWithWindows()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
        if (key == null) return;
        if (Current.StartWithWindows)
            key.SetValue("EkranBolucu", $"\"{Environment.ProcessPath}\" --tray");
        else
            key.DeleteValue("EkranBolucu", false);
    }
}
