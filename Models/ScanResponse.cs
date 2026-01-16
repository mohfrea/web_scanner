using System.Text.Json.Serialization;

namespace ScannerBridge.Models;

public class ScanResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("data")]
    public object? Data { get; set; }

    [JsonPropertyName("imageData")]
    public string? ImageData { get; set; } // Base64 fallback if binary not supported

    [JsonPropertyName("imageSize")]
    public long? ImageSize { get; set; }

    [JsonPropertyName("format")]
    public string? Format { get; set; }
}
