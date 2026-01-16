using ScannerBridge.Models;

namespace ScannerBridge.Services;

public interface IScannerService
{
    Task<List<DeviceInfo>> GetDevicesAsync();
    Task<byte[]?> ScanAsync(string deviceId, string protocol, ScanParameters parameters);
}

public class ScanParameters
{
    public int Dpi { get; set; } = 300;
    public ColorMode ColorMode { get; set; } = ColorMode.Color;
    public OutputFormat OutputFormat { get; set; } = OutputFormat.PNG;
    public ScanSource ScanSource { get; set; } = ScanSource.Glass;
}

public enum ColorMode
{
    Color,
    Grayscale,
    BW
}

public enum OutputFormat
{
    PNG,
    JPG,
    PDF
}

public enum ScanSource
{
    Glass,    // Flatbed/glass scanner
    Feeder    // Document feeder/ADF
}
