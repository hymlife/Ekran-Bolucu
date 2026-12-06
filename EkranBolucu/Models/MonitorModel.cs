namespace EkranBolucu.Models;

public sealed class MonitorModel
{
    public IntPtr Handle { get; init; }
    public int Number { get; init; }
    public string DeviceName { get; init; } = "";
    public string DeviceId { get; init; } = "";
    public string FriendlyName { get; init; } = "";
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public int ScalePercent { get; init; } = 100;
    public bool IsPrimary { get; init; }
    public int WorkX { get; init; }
    public int WorkY { get; init; }
    public int WorkW { get; init; }
    public int WorkH { get; init; }

    /// <summary>Düzenlerin monitöre bağlanma anahtarı: cihaz kimliği + çözünürlük.</summary>
    public string Key => $"{DeviceId}|{Width}x{Height}";
}
