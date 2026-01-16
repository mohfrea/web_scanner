using System.Text.Json.Serialization;

namespace ScannerBridge.Models;

public class ScanRequest
{
    [JsonPropertyName("command")]
    public string Command { get; set; } = string.Empty;

    [JsonPropertyName("deviceId")]
    public string? DeviceId { get; set; }

    [JsonPropertyName("protocol")]
    public string? Protocol { get; set; } // "TWAIN" or "WIA"

    [JsonPropertyName("dpi")]
    public int? Dpi { get; set; } = 300;

    [JsonPropertyName("colorMode")]
    public string? ColorMode { get; set; } = "color"; // "color", "grayscale", "bw"

    [JsonPropertyName("outputFormat")]
    public string? OutputFormat { get; set; } = "PNG"; // "PNG", "JPG", "PDF"

    [JsonPropertyName("scanSource")]
    public string? ScanSource { get; set; } = "glass"; // "glass" or "feeder"

    [JsonPropertyName("token")]
    public string? Token { get; set; }
}
