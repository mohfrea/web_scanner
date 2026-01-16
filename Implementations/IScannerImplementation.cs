using ScannerBridge.Models;
using ScannerBridge.Services;

namespace ScannerBridge.Implementations;

public interface IScannerImplementation
{
    Task<List<DeviceInfo>> GetDevicesAsync();
    Task<byte[]?> ScanAsync(string deviceId, ScanParameters parameters);
}
