using System.Text.Json.Serialization;

namespace ScannerBridge.Models;

public class DeviceInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("protocol")]
    public string Protocol { get; set; } = string.Empty; // "TWAIN" or "WIA"

    [JsonPropertyName("capabilities")]
    public DeviceCapabilities? Capabilities { get; set; }
}

public class DeviceCapabilities
{
    [JsonPropertyName("supportsColor")]
    public bool SupportsColor { get; set; }

    [JsonPropertyName("supportsGrayscale")]
    public bool SupportsGrayscale { get; set; }

    [JsonPropertyName("supportsBW")]
    public bool SupportsBW { get; set; }

    [JsonPropertyName("minDpi")]
    public int MinDpi { get; set; } = 75;

    [JsonPropertyName("maxDpi")]
    public int MaxDpi { get; set; } = 1200;

    [JsonPropertyName("supportedFormats")]
    public List<string> SupportedFormats { get; set; } = new();
}
