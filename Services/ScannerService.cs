using ScannerBridge.Models;
using ScannerBridge.Implementations;

namespace ScannerBridge.Services;

public class ScannerService : IScannerService
{
    private readonly WiaScanner _wiaScanner;

    public ScannerService()
    {
        _wiaScanner = new WiaScanner();
    }

    public async Task<List<DeviceInfo>> GetDevicesAsync()
    {
        Console.WriteLine("=== Starting device enumeration ===");
        
        try
        {
            // Get WIA devices
            Console.WriteLine("[ScannerService] Querying WIA devices...");
            var wiaDevices = await _wiaScanner.GetDevicesAsync();
            Console.WriteLine($"[ScannerService] WIA: {wiaDevices.Count} device(s) found");
            Console.WriteLine($"=== Device enumeration complete: {wiaDevices.Count} total device(s) ===");
            return wiaDevices;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ScannerService] Error getting WIA devices: {ex.Message}");
            Console.WriteLine($"[ScannerService] Stack trace: {ex.StackTrace}");
            return new List<DeviceInfo>();
        }
    }

    public async Task<byte[]?> ScanAsync(string deviceId, string protocol, ScanParameters parameters)
    {
        // Only WIA is supported now
        if (!protocol.Equals("WIA", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException($"Protocol '{protocol}' is not supported. Only WIA is supported.");
        }
        
        return await _wiaScanner.ScanAsync(deviceId, parameters);
    }
}
