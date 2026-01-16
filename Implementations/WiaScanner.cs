using ScannerBridge.Models;
using ScannerBridge.Services;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace ScannerBridge.Implementations;

public class WiaScanner : IScannerImplementation
{
    public async Task<List<DeviceInfo>> GetDevicesAsync()
    {
        var devices = new List<DeviceInfo>();

        try
        {
            Console.WriteLine("[WIA] Starting device enumeration...");
            // Use COM interop to access WIA
            var wiaManager = new WiaManager();
            var wiaDevices = wiaManager.GetDevices();
            
            Console.WriteLine($"[WIA] Found {wiaDevices.Count} WIA scanner device(s)");
            
            foreach (var device in wiaDevices)
            {
                devices.Add(new DeviceInfo
                {
                    Id = $"WIA_{device.Id}",
                    Name = device.Name,
                    Protocol = "WIA",
                    Capabilities = new DeviceCapabilities
                    {
                        SupportsColor = true,
                        SupportsGrayscale = true,
                        SupportsBW = true,
                        MinDpi = 75,
                        MaxDpi = 1200,
                        SupportedFormats = new List<string> { "PNG", "JPG" }
                    }
                });
                Console.WriteLine($"[WIA] Added device: {device.Name} (ID: {device.Id})");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WIA] Error enumerating WIA devices: {ex.Message}");
            Console.WriteLine($"[WIA] Stack trace: {ex.StackTrace}");
        }
        finally
        {
            Console.WriteLine($"[WIA] Device enumeration complete. Total devices: {devices.Count}");
        }

        return await Task.FromResult(devices);
    }

    public async Task<byte[]?> ScanAsync(string deviceId, ScanParameters parameters)
    {
        return await Task.Run(() =>
        {
            WiaManager? wiaManager = null;
            try
            {
                wiaManager = new WiaManager();
                var deviceIdOnly = deviceId.Replace("WIA_", "");
                using var image = wiaManager.Scan(deviceIdOnly, parameters);
                
                if (image == null)
                {
                    return null;
                }

                // Convert to requested format
                using var ms = new MemoryStream();
                var format = parameters.OutputFormat switch
                {
                    OutputFormat.PNG => ImageFormat.Png,
                    OutputFormat.JPG => ImageFormat.Jpeg,
                    _ => ImageFormat.Png
                };
                
                image.Save(ms, format);
                return ms.ToArray();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WIA scan error: {ex.Message}");
                throw;
            }
            finally
            {
                wiaManager?.Dispose();
            }
        });
    }
}

// WIA COM Interop wrapper
internal class WiaManager : IDisposable
{
    private dynamic? _wiaManager;
    private bool _disposed = false;

    public WiaManager()
    {
        try
        {
            var wiaType = Type.GetTypeFromProgID("WIA.CommonDialog");
            _wiaManager = Activator.CreateInstance(wiaType!)!;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to initialize WIA: {ex.Message}");
        }
    }

    public List<WiaDeviceInfo> GetDevices()
    {
        var devices = new List<WiaDeviceInfo>();
        dynamic? deviceManager = null;

        try
        {
            Console.WriteLine("Initializing WIA DeviceManager...");
            var deviceManagerType = Type.GetTypeFromProgID("WIA.DeviceManager");
            if (deviceManagerType == null)
            {
                Console.WriteLine("ERROR: WIA.DeviceManager ProgID not found. WIA may not be available on this system.");
                return devices;
            }

            deviceManager = Activator.CreateInstance(deviceManagerType!)!;
            dynamic dm = deviceManager;
            var deviceInfos = dm.DeviceInfos;

            int totalDevices = 0;
            int scannerDevices = 0;

            Console.WriteLine("Enumerating WIA devices...");
            
            // Try to get count first
            try
            {
                int count = deviceInfos.Count;
                Console.WriteLine($"DeviceInfos collection has {count} item(s)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not get device count: {ex.Message}");
            }

            foreach (dynamic deviceInfo in deviceInfos)
            {
                totalDevices++;
                try
                {
                    int deviceType = 0;
                    string? deviceId = null;
                    string? deviceName = null;

                    // Try multiple methods to access COM properties
                    // Method 1: Try direct property access (works in some cases)
                    try
                    {
                        deviceId = deviceInfo.DeviceID?.ToString();
                        deviceName = deviceInfo.Name?.ToString();
                        var typeObj = deviceInfo.Type;
                        if (typeObj != null)
                        {
                            deviceType = Convert.ToInt32(typeObj);
                        }
                        Console.WriteLine($"  Method 1 (direct): ID={deviceId}, Name={deviceName}, Type={deviceType}");
                    }
                    catch (Exception ex1)
                    {
                        Console.WriteLine($"  Method 1 failed: {ex1.Message}");
                    }

                    // Method 2: Use Properties collection with indexer (WIA property IDs)
                    if (deviceId == null || deviceName == null || deviceType == 0)
                    {
                        try
                        {
                            dynamic properties = deviceInfo.Properties;
                            
                            // WIA Property IDs: 
                            // WIA_DIP_DEV_ID = "{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}"
                            // WIA_DIP_DEV_NAME = "{B96B3CA0-0728-11D3-9D7B-0000F81EF32E}"
                            // WIA_DIP_DEV_TYPE = "{6BDD1FC5-810F-11D0-BEC7-08002BE2092F}"
                            
                            if (deviceId == null)
                            {
                                try
                                {
                                    var prop = properties["{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}"];
                                    deviceId = prop?.Value?.ToString();
                                }
                                catch
                                {
                                    try { deviceId = properties["DeviceID"]?.Value?.ToString(); } catch { }
                                }
                            }
                            
                            if (deviceName == null)
                            {
                                try
                                {
                                    var prop = properties["{B96B3CA0-0728-11D3-9D7B-0000F81EF32E}"];
                                    deviceName = prop?.Value?.ToString();
                                }
                                catch
                                {
                                    try { deviceName = properties["Name"]?.Value?.ToString(); } catch { }
                                }
                            }
                            
                            if (deviceType == 0)
                            {
                                try
                                {
                                    var prop = properties["{6BDD1FC5-810F-11D0-BEC7-08002BE2092F}"];
                                    var typeVal = prop?.Value;
                                    if (typeVal != null) deviceType = Convert.ToInt32(typeVal);
                                }
                                catch
                                {
                                    try 
                                    { 
                                        var typeVal = properties["Type"]?.Value;
                                        if (typeVal != null) deviceType = Convert.ToInt32(typeVal);
                                    } 
                                    catch { }
                                }
                            }
                            
                            Console.WriteLine($"  Method 2 (Properties indexer): ID={deviceId}, Name={deviceName}, Type={deviceType}");
                        }
                        catch (Exception ex2)
                        {
                            Console.WriteLine($"  Method 2 failed: {ex2.Message}");
                        }
                    }

                    // Method 3: Iterate through all properties
                    if (deviceId == null || deviceName == null || deviceType == 0)
                    {
                        try
                        {
                            dynamic properties = deviceInfo.Properties;
                            int propCount = properties.Count;
                            Console.WriteLine($"  Properties collection has {propCount} items");
                            
                            for (int i = 1; i <= propCount; i++)
                            {
                                try
                                {
                                    dynamic prop = properties[i];
                                    string? propName = prop?.Name?.ToString();
                                    object? propValue = prop?.Value;
                                    
                                    if (propName != null && propValue != null)
                                    {
                                        Console.WriteLine($"    Prop[{i}]: {propName} = {propValue}");
                                        
                                        if (propName.Contains("DeviceID") || propName.Contains("DEV_ID"))
                                        {
                                            deviceId = propValue.ToString();
                                        }
                                        else if (propName.Contains("Name") || propName.Contains("DEV_NAME"))
                                        {
                                            deviceName = propValue.ToString();
                                        }
                                        else if (propName.Contains("Type") || propName.Contains("DEV_TYPE"))
                                        {
                                            deviceType = Convert.ToInt32(propValue);
                                        }
                                    }
                                }
                                catch (Exception propEx)
                                {
                                    Console.WriteLine($"    Error reading property {i}: {propEx.Message}");
                                }
                            }
                            
                            Console.WriteLine($"  Method 3 (iteration): ID={deviceId}, Name={deviceName}, Type={deviceType}");
                        }
                        catch (Exception ex3)
                        {
                            Console.WriteLine($"  Method 3 failed: {ex3.Message}");
                        }
                    }

                    if (deviceId == null || deviceName == null)
                    {
                        Console.WriteLine($"  Device #{totalDevices}: Could not read properties (ID or Name missing)");
                        Console.WriteLine($"    Final values: ID={deviceId ?? "null"}, Name={deviceName ?? "null"}, Type={deviceType}");
                        continue;
                    }

                    Console.WriteLine($"  Found device: {deviceName} (Type: {deviceType}, ID: {deviceId})");

                    // WIA device types: 
                    // 1 = Scanner (WiaDeviceType.ScannerDeviceType)
                    // 2 = Camera (WiaDeviceType.CameraDeviceType)
                    // 3 = Video (WiaDeviceType.VideoDeviceType)
                    // Some devices report combined values or flags (e.g., 65538 = 0x00010002)
                    // We'll check if it's a scanner by trying to connect and see if it has scanner items
                    
                    bool isScanner = false;
                    
                    // Check 1: Direct type match
                    if (deviceType == 1)
                    {
                        isScanner = true;
                        Console.WriteLine($"    -> Type is 1 (Scanner)");
                    }
                    // Check 2: Type might be a flag combination or different representation
                    // 65538 = 0x00010002 - some scanners report this instead of 1
                    // Also accept if type is not Camera (2) or Video (3)
                    else if (deviceType == 65538 || (deviceType != 2 && deviceType != 3 && deviceType != 0))
                    {
                        // Try to verify by connecting to the device and checking for scanner items
                        try
                        {
                            dynamic? testDevice = deviceInfo.Connect();
                            if (testDevice != null)
                            {
                                // Check if device has items (scanners have items)
                                int itemCount = testDevice.Items.Count;
                                Console.WriteLine($"    -> Device has {itemCount} item(s)");
                                
                                // If it has items, it's likely a scanner
                                if (itemCount > 0)
                                {
                                    isScanner = true;
                                    Console.WriteLine($"    -> Verified as scanner (has {itemCount} item(s))");
                                }
                                
                                // Clean up
                                if (Marshal.IsComObject(testDevice))
                                {
                                    Marshal.ReleaseComObject(testDevice);
                                }
                            }
                        }
                        catch (Exception verifyEx)
                        {
                            Console.WriteLine($"    -> Could not verify device type: {verifyEx.Message}");
                            // If type is 65538 or not a known non-scanner type, assume it's a scanner
                            // (since user confirmed it works in NAPS2)
                            if (deviceType == 65538)
                            {
                                isScanner = true;
                                Console.WriteLine($"    -> Assuming scanner based on type {deviceType} (known scanner type)");
                            }
                            else if (deviceType != 2 && deviceType != 3)
                            {
                                isScanner = true;
                                Console.WriteLine($"    -> Assuming scanner based on type {deviceType}");
                            }
                        }
                    }
                    // Check 3: If type is 0 or unknown but we have a name, try to verify
                    else if (deviceType == 0 && deviceName != null)
                    {
                        Console.WriteLine($"    -> Type is 0, trying to verify by connecting...");
                        try
                        {
                            dynamic testDevice = deviceInfo.Connect();
                            if (testDevice != null && testDevice.Items.Count > 0)
                            {
                                isScanner = true;
                                Console.WriteLine($"    -> Verified as scanner");
                                if (Marshal.IsComObject(testDevice))
                                {
                                    Marshal.ReleaseComObject(testDevice);
                                }
                            }
                        }
                        catch
                        {
                            // If we can't verify, skip it
                            Console.WriteLine($"    -> Could not verify, skipping");
                        }
                    }

                    if (isScanner)
                    {
                        scannerDevices++;
                        devices.Add(new WiaDeviceInfo
                        {
                            Id = deviceId,
                            Name = deviceName
                        });
                        Console.WriteLine($"    -> Added scanner: {deviceName}");
                    }
                    else
                    {
                        Console.WriteLine($"    -> Skipped (not a scanner, type={deviceType})");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"    ERROR reading device #{totalDevices} properties: {ex.Message}");
                    Console.WriteLine($"    Exception type: {ex.GetType().Name}");
                    if (ex.InnerException != null)
                    {
                        Console.WriteLine($"    Inner exception: {ex.InnerException.Message}");
                    }
                    Console.WriteLine($"    Stack trace: {ex.StackTrace}");
                }
            }

            Console.WriteLine($"WIA enumeration complete: {totalDevices} total devices, {scannerDevices} scanners found");
        }
        catch (COMException comEx)
        {
            Console.WriteLine($"COM Error getting WIA devices: {comEx.Message} (HRESULT: 0x{comEx.ErrorCode:X8})");
            Console.WriteLine($"Stack trace: {comEx.StackTrace}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting WIA devices: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
        finally
        {
            if (deviceManager != null && Marshal.IsComObject(deviceManager))
            {
                Marshal.ReleaseComObject(deviceManager);
            }
        }

        return devices;
    }

    public Bitmap? Scan(string deviceId, ScanParameters parameters)
    {
        dynamic? deviceManager = null;
        dynamic? device = null;
        dynamic? item = null;

        try
        {
            var deviceManagerType = Type.GetTypeFromProgID("WIA.DeviceManager");
            deviceManager = Activator.CreateInstance(deviceManagerType!)!;
            dynamic dm = deviceManager;

            // Find device
            foreach (dynamic deviceInfo in dm.DeviceInfos)
            {
                if (deviceInfo.DeviceID == deviceId && deviceInfo.Type == 1)
                {
                    device = deviceInfo.Connect();
                    break;
                }
            }

            if (device == null)
            {
                throw new Exception($"WIA device '{deviceId}' not found");
            }

            // Get scanner item (typically Items[1] is the root scanner item)
            if (device.Items.Count == 0)
            {
                throw new Exception("WIA device has no items");
            }

            int itemCount = device.Items.Count;
            Console.WriteLine($"[WIA] Device has {itemCount} item(s)");
            
            // First, try to find a feeder item in child items (by category)
            // Then check if feeder is supported through DocumentHandlingCapabilities
            dynamic? rootItem = device.Items[1];
            bool feederSupported = false;
            bool useFeederItem = false;
            
            // Check if we need feeder
            if (parameters.ScanSource == Services.ScanSource.Feeder)
            {
                Console.WriteLine($"[WIA] Looking for feeder/ADF support...");
                
                // Method 1: Check for feeder child items by category
                try
                {
                    // Check all items for feeder category
                    for (int i = 1; i <= itemCount; i++)
                    {
                        try
                        {
                            dynamic testItem = device.Items[i];
                            dynamic itemProperties = testItem.Properties;
                            
                            // Look for Item Category property
                            foreach (dynamic prop in itemProperties)
                            {
                                string? propName = prop?.Name?.ToString();
                                string? propValue = prop?.Value?.ToString();
                                
                                if (propName != null && propValue != null)
                                {
                                    // WIA_CATEGORY_FEEDER GUID or name
                                    if (propName.Contains("Category") || propName.Contains("CATEGORY"))
                                    {
                                        string propValueUpper = propValue.ToUpperInvariant();
                                        if (propValueUpper.Contains("FEEDER") || 
                                            propValueUpper.Contains("ADF") ||
                                            propValueUpper == "{00000000-0000-0000-0000-000000000002}") // WIA_CATEGORY_FEEDER GUID
                                        {
                                            Console.WriteLine($"[WIA] Found feeder item at index {i}");
                                            rootItem = testItem;
                                            useFeederItem = true;
                                            feederSupported = true;
                                            break;
                                        }
                                    }
                                }
                            }
                            
                            if (useFeederItem) break;
                        }
                        catch { }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[WIA] Error checking item categories: {ex.Message}");
                }
                
                // Method 2: Check DocumentHandlingCapabilities property on root item
                if (!feederSupported)
                {
                    try
                    {
                        dynamic itemProperties = rootItem.Properties;
                        int propCount = itemProperties.Count;
                        Console.WriteLine($"[WIA] Root item has {propCount} properties");
                        
                        // List all properties for debugging
                        Console.WriteLine($"[WIA] Listing all properties:");
                        foreach (dynamic prop in itemProperties)
                        {
                            try
                            {
                                string? propName = prop?.Name?.ToString();
                                object? propValue = prop?.Value;
                                string propValueStr = propValue?.ToString() ?? "null";
                                Console.WriteLine($"[WIA]   Property: {propName} = {propValueStr}");
                            }
                            catch { }
                        }
                        
                        // Look for Document Handling Capabilities
                        // WIA_DPS_DOCUMENT_HANDLING_CAPABILITIES = 3086
                        // FEED flag = 1
                        foreach (dynamic prop in itemProperties)
                        {
                            string? propName = prop?.Name?.ToString();
                            if (propName != null)
                            {
                                string propNameUpper = propName.ToUpperInvariant();
                                
                                // Check for capabilities property
                                if (propNameUpper.Contains("DOCUMENT HANDLING CAPABILITIES") ||
                                    propNameUpper.Contains("DOCUMENT_HANDLING_CAPABILITIES") ||
                                    propNameUpper.Contains("HANDLING CAPABILITIES") ||
                                    propNameUpper.Contains("CAPABILITIES"))
                                {
                                    try
                                    {
                                        int capabilities = Convert.ToInt32(prop.Value);
                                        Console.WriteLine($"[WIA] Found capabilities property: {propName} = 0x{capabilities:X} ({capabilities})");
                                        // FEED flag (bit 0) = 1 means feeder is supported
                                        // FLAT flag (bit 1) = 2 means flatbed is supported
                                        if ((capabilities & 0x1) != 0) // FEED bit is set
                                        {
                                            feederSupported = true;
                                            Console.WriteLine($"[WIA] Feeder supported (FEED bit is set)");
                                        }
                                        else
                                        {
                                            Console.WriteLine($"[WIA] Feeder not detected in capabilities, but will try anyway");
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        Console.WriteLine($"[WIA] Error reading capabilities value: {ex.Message}");
                                    }
                                    break;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[WIA] Error checking capabilities: {ex.Message}");
                    }
                }
                
                // If we still haven't detected feeder support, be lenient and try anyway
                // (user knows the feeder exists, so we'll attempt to use it)
                if (!feederSupported)
                {
                    Console.WriteLine($"[WIA] Feeder support not explicitly detected, but will attempt to use feeder anyway");
                    feederSupported = true; // Allow the attempt
                }
            }
            else
            {
                Console.WriteLine($"[WIA] Using flatbed/glass (default)");
            }

            item = rootItem;

            // Configure scan parameters
            SetWiaProperty(item, "Horizontal Resolution", parameters.Dpi);
            SetWiaProperty(item, "Vertical Resolution", parameters.Dpi);
            
            var colorMode = parameters.ColorMode switch
            {
                Services.ColorMode.Color => 1,
                Services.ColorMode.Grayscale => 2,
                Services.ColorMode.BW => 4,
                _ => 1
            };
            SetWiaProperty(item, "Current Intent", colorMode);
            
            // Set document handling source (feeder vs flatbed)
            // Only need to set if using properties (not if we found a separate feeder item)
            if (parameters.ScanSource == Services.ScanSource.Feeder && !useFeederItem)
            {
                Console.WriteLine($"[WIA] Setting document handling to feeder...");
                // WIA_DPS_DOCUMENT_HANDLING_SELECT
                // FEEDER = 1, FLATBED = 2
                // Try multiple property names and values
                bool setSuccess = false;
                
                // Try different property names and values
                string[] propertyNames = {
                    "Document Handling Select",
                    "DocumentHandlingSelect",
                    "Document Handling",
                    "Pages",
                    "Page",
                    "Source",
                    "Scan Source"
                };
                
                // Try different values (some drivers use different values)
                int[] feederValues = { 1, 256, 257, 0x100, 0x101 }; // FEEDER values
                
                foreach (string propName in propertyNames)
                {
                    foreach (int value in feederValues)
                    {
                        if (SetWiaProperty(item, propName, value))
                        {
                            Console.WriteLine($"[WIA] Successfully set {propName} = {value}");
                            setSuccess = true;
                            break;
                        }
                    }
                    if (setSuccess) break;
                }
                
                if (!setSuccess)
                {
                    Console.WriteLine($"[WIA] Warning: Could not set feeder property, but continuing with scan");
                }
            }
            else if (parameters.ScanSource == Services.ScanSource.Glass)
            {
                Console.WriteLine($"[WIA] Setting document handling to flatbed...");
                SetWiaProperty(item, "Document Handling Select", 2); // FLATBED
                SetWiaProperty(item, "DocumentHandlingSelect", 2);
            }

            // Perform scan using Transfer method (no UI)
            dynamic imageFile = item.Transfer("{B96B3CAE-0728-11D3-9D7B-0000F81EF32E}"); // WIA_FORMAT_PNG

            if (imageFile != null)
            {
                var imageData = (byte[])imageFile.FileData.BinaryData;
                using var ms = new MemoryStream(imageData);
                return new Bitmap(System.Drawing.Image.FromStream(ms));
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"WIA scan error: {ex.Message}");
            throw;
        }
        finally
        {
            // Clean up COM objects
            if (item != null && Marshal.IsComObject(item))
            {
                Marshal.ReleaseComObject(item);
            }
            if (device != null && Marshal.IsComObject(device))
            {
                Marshal.ReleaseComObject(device);
            }
            if (deviceManager != null && Marshal.IsComObject(deviceManager))
            {
                Marshal.ReleaseComObject(deviceManager);
            }
        }
    }

    private bool SetWiaProperty(dynamic item, string propertyName, object value)
    {
        try
        {
            dynamic properties = item.Properties;
            
            // Try by name first
            foreach (dynamic prop in properties)
            {
                string? propName = prop?.Name?.ToString();
                if (propName != null && propName.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    prop.Value = value;
                    Console.WriteLine($"[WIA] Set property {propertyName} = {value}");
                    return true;
                }
            }
            
            // Try by indexer
            try
            {
                dynamic prop = properties[propertyName];
                if (prop != null)
                {
                    prop.Value = value;
                    Console.WriteLine($"[WIA] Set property {propertyName} = {value} (via indexer)");
                    return true;
                }
            }
            catch { }
            
            return false;
        }
        catch (Exception ex)
        {
            // Property might not exist or be read-only
            Console.WriteLine($"[WIA] Could not set property {propertyName}: {ex.Message}");
            return false;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_wiaManager != null && Marshal.IsComObject(_wiaManager))
            {
                Marshal.ReleaseComObject(_wiaManager);
            }
            _disposed = true;
        }
    }
}

internal class WiaDeviceInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
