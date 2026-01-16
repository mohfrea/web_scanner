# Scanner Bridge

<div align="center">

**A Windows desktop application that bridges web applications with local scanner hardware via WebSocket**

[![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)
[![Windows](https://img.shields.io/badge/Windows-10%2F11-blue)](https://www.microsoft.com/windows)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

[Features](#features) • [Installation](#installation) • [Usage](#usage) • [Documentation](#documentation) • [Examples](#examples)

</div>

---

## 📋 Table of Contents

- [Overview](#overview)
- [Features](#features)
- [Architecture](#architecture)
- [Installation](#installation)
- [Quick Start](#quick-start)
- [Usage](#usage)
- [API Reference](#api-reference)
- [Examples](#examples)
- [Building from Source](#building-from-source)
- [Publishing](#publishing)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [License](#license)

---

## 🎯 Overview

Scanner Bridge is a Windows desktop application that acts as a bridge between web applications and local scanner hardware. It runs as a system tray application and provides a WebSocket server that allows web applications to:

- **Detect** available scanner devices
- **Configure** scan parameters (DPI, color mode, format, source)
- **Execute** scans remotely
- **Receive** scanned images as binary data

Perfect for web-based document management systems, CRMs, or any application that needs scanner integration without requiring browser plugins or native extensions.

---

## ✨ Features

### 🔌 WebSocket Server
- **Localhost-only** binding (`ws://127.0.0.1:8765`)
- **Token-based authentication** for security
- **Binary data transfer** for efficient image delivery
- **Single-client connection** limit
- **Automatic reconnection** support

### 🖨️ Scanner Support
- **WIA Protocol** (Windows Image Acquisition) - Fully implemented
- **Device enumeration** - Automatic detection of connected scanners
- **Multiple scan sources** - Glass/Flatbed and Feeder/ADF support
- **Flexible configuration** - DPI, color mode, output format

### 🖥️ Windows Integration
- **System tray** application - No console window
- **Context menu** - Easy access to options
- **Startup management** - Run on Windows startup
- **Test page launcher** - Built-in HTML test client

### 🔒 Security
- **Localhost binding only** - No external network access
- **Token authentication** - Prevents unauthorized access
- **No filesystem exposure** - Secure data handling
- **Binary data transfer** - No base64 encoding overhead

### 📦 Distribution
- **Single portable EXE** - Everything embedded (~171 MB)
- **Self-contained** - No .NET runtime installation required
- **Automatic setup** - URL reservation handled automatically
- **Cross-compatible** - Works on Windows 10 and 11 (x64)

---

## 🏗️ Architecture

```
ScannerBridge/
├── Models/              # Data models (ScanRequest, ScanResponse, DeviceInfo)
├── Services/            # Scanner service abstraction layer
├── Implementations/     # Protocol implementations (WIA)
├── WebSocket/           # WebSocket server implementation
├── TrayIcon/            # System tray icon and menu
├── Utils/               # Utility classes (URL reservation, etc.)
└── Program.cs           # Application entry point
```

### Design Principles

- **Separation of Concerns**: Clean separation between WebSocket layer, scanner abstraction, and implementations
- **Extensibility**: Easy to add new scanner protocols (e.g., TWAIN)
- **Security First**: Localhost-only, token authentication, no external exposure
- **User Experience**: System tray integration, automatic setup, error handling

---

## 🚀 Installation

### Prerequisites

- **Windows 10 or 11** (64-bit)
- **Scanner drivers** installed (Windows should detect automatically)
- **No .NET runtime required** (self-contained EXE includes everything)

### Download

1. Download `ScannerBridge.exe` from the [Releases](https://github.com/yourusername/scanner-bridge/releases) page
2. Place the EXE in any directory (it's portable)
3. Double-click to run

### First Run Setup

**Automatic Setup**: The application handles URL reservation automatically.

1. Run `ScannerBridge.exe` for the first time
2. If prompted, click **"Yes"** to create URL reservation (requires Administrator approval once)
3. After setup, the app runs normally without Administrator privileges
4. Look for the Scanner Bridge icon in the system tray

**That's it!** The app is now running and ready to accept connections.

---

## 🏃 Quick Start

### 1. Start Scanner Bridge

Run `ScannerBridge.exe` and verify it's running (check system tray icon).

### 2. Connect from Web Application

```javascript
const ws = new WebSocket('ws://127.0.0.1:8765/');
const AUTH_TOKEN = 'scanner-bridge-token-2024';

ws.onopen = () => {
  // List available devices
  ws.send(JSON.stringify({
    command: 'LIST_DEVICES',
    token: AUTH_TOKEN
  }));
};
```

### 3. Scan a Document

```javascript
ws.send(JSON.stringify({
  command: 'SCAN',
  deviceId: 'WIA_{device-id}',
  protocol: 'WIA',
  dpi: 300,
  colorMode: 'color',
  outputFormat: 'PNG',
  scanSource: 'Glass',
  token: AUTH_TOKEN
}));
```

### 4. Receive Image

```javascript
ws.onmessage = (event) => {
  if (event.data instanceof Blob) {
    // Binary image data received
    const imageUrl = URL.createObjectURL(event.data);
    // Display or use the image
  }
};
```

See [Examples](#examples) for complete working code.

---

## 📖 Usage

### System Tray Options

Right-click the Scanner Bridge icon in the system tray:

- **Open Test Page** - Opens the built-in HTML test client in your browser
- **Run on Startup** - Toggle to start automatically with Windows
- **Exit** - Close the application

### WebSocket Endpoint

```
ws://127.0.0.1:8765/
```

### Authentication Token

Default token: `scanner-bridge-token-2024`

> **Security Note**: Change this token in production by modifying the code or using environment variables.

---

## 📚 API Reference

### Commands

#### LIST_DEVICES

List all available scanner devices.

**Request:**
```json
{
  "command": "LIST_DEVICES",
  "token": "scanner-bridge-token-2024"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Found 1 device(s)",
  "data": [
    {
      "id": "WIA_{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0029",
      "name": "HP OfficeJet Pro 7720 (USB) #2",
      "protocol": "WIA",
      "capabilities": {
        "supportsColor": true,
        "supportsGrayscale": true,
        "supportsBW": true,
        "minDpi": 75,
        "maxDpi": 1200,
        "supportedFormats": ["PNG", "JPG"]
      }
    }
  ]
}
```

#### SCAN

Execute a scan operation.

**Request:**
```json
{
  "command": "SCAN",
  "deviceId": "WIA_{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0029",
  "protocol": "WIA",
  "dpi": 300,
  "colorMode": "color",
  "outputFormat": "PNG",
  "scanSource": "Glass",
  "token": "scanner-bridge-token-2024"
}
```

**Parameters:**
- `deviceId` (required): Device ID from LIST_DEVICES response
- `protocol` (required): "WIA" (TWAIN not yet implemented)
- `dpi` (optional): Resolution (75-1200, default: 300)
- `colorMode` (optional): "color", "grayscale", or "bw" (default: "color")
- `outputFormat` (optional): "PNG" or "JPG" (default: "PNG")
- `scanSource` (optional): "Glass" (flatbed) or "Feeder" (ADF, default: "Glass")
- `token` (required): Authentication token

**Response (JSON):**
```json
{
  "success": true,
  "message": "Scan completed",
  "imageSize": 1234567,
  "format": "PNG"
}
```

**Response (Binary):**
After the JSON response, binary image data is sent in one or more WebSocket binary frames. The total size matches `imageSize` from the JSON response.

### Error Responses

```json
{
  "success": false,
  "error": "Error message here"
}
```

Common errors:
- `"Authentication failed"` - Invalid token
- `"Unknown command: {command}"` - Invalid command name
- `"deviceId and protocol are required"` - Missing required parameters
- `"Scan failed or returned no data"` - Scanner operation failed
- `"Not connected to scanner bridge"` - WebSocket not connected

---

## 💡 Examples

### JavaScript/TypeScript Example

```javascript
class ScannerBridgeClient {
  constructor(url = 'ws://127.0.0.1:8765/', token = 'scanner-bridge-token-2024') {
    this.url = url;
    this.token = token;
    this.ws = null;
    this.devices = [];
    this.onDevicesUpdate = null;
    this.onImageReceived = null;
  }

  connect() {
    return new Promise((resolve, reject) => {
      this.ws = new WebSocket(this.url);
      
      this.ws.onopen = () => {
        console.log('Connected to Scanner Bridge');
        this.listDevices();
        resolve();
      };

      this.ws.onmessage = (event) => {
        if (event.data instanceof Blob) {
          // Binary image data
          if (this.onImageReceived) {
            this.onImageReceived(event.data);
          }
        } else {
          // JSON response
          const response = JSON.parse(event.data);
          this.handleResponse(response);
        }
      };

      this.ws.onerror = (error) => {
        console.error('WebSocket error:', error);
        reject(error);
      };

      this.ws.onclose = () => {
        console.log('Disconnected from Scanner Bridge');
      };
    });
  }

  listDevices() {
    this.send({
      command: 'LIST_DEVICES',
      token: this.token
    });
  }

  scan(deviceId, options = {}) {
    return new Promise((resolve, reject) => {
      this.imageResolve = resolve;
      this.imageReject = reject;
      this.imageBuffer = [];
      this.expectedSize = 0;

      this.send({
        command: 'SCAN',
        deviceId: deviceId,
        protocol: options.protocol || 'WIA',
        dpi: options.dpi || 300,
        colorMode: options.colorMode || 'color',
        outputFormat: options.outputFormat || 'PNG',
        scanSource: options.scanSource || 'Glass',
        token: this.token
      });
    });
  }

  handleResponse(response) {
    if (response.success && response.data && Array.isArray(response.data)) {
      this.devices = response.data;
      if (this.onDevicesUpdate) {
        this.onDevicesUpdate(this.devices);
      }
    } else if (response.success && response.imageSize !== undefined) {
      this.expectedSize = response.imageSize;
    } else if (!response.success) {
      if (this.imageReject) {
        this.imageReject(new Error(response.error || response.message));
        this.imageReject = null;
      }
    }
  }

  send(data) {
    if (this.ws && this.ws.readyState === WebSocket.OPEN) {
      this.ws.send(JSON.stringify(data));
    } else {
      throw new Error('WebSocket is not connected');
    }
  }

  disconnect() {
    if (this.ws) {
      this.ws.close();
      this.ws = null;
    }
  }
}

// Usage
const scanner = new ScannerBridgeClient();
await scanner.connect();

scanner.onDevicesUpdate = (devices) => {
  console.log('Available devices:', devices);
};

// Scan from first device
const devices = scanner.devices;
if (devices.length > 0) {
  const imageBlob = await scanner.scan(devices[0].id, {
    dpi: 300,
    colorMode: 'color',
    scanSource: 'Glass'
  });
  
  const imageUrl = URL.createObjectURL(imageBlob);
  console.log('Scanned image:', imageUrl);
}
```

### React Hook Example

See [`src/hooks/useScannerBridge.js`](src/hooks/useScannerBridge.js) for a complete React hook implementation.

### HTML Test Client

The application includes `example-client.html` which provides a complete working example. Access it via:
- **System tray** → Right-click icon → "Open Test Page"
- Or open `example-client.html` directly in your browser

---

## 🔧 Building from Source

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10/11 (64-bit)
- Visual Studio 2022 or VS Code (optional)

### Clone Repository

```bash
git clone https://github.com/yourusername/scanner-bridge.git
cd scanner-bridge
```

### Build

```bash
# Debug build
dotnet build

# Release build
dotnet build -c Release
```

### Run

```bash
# Debug mode
dotnet run

# Or run the built EXE
dotnet run -c Release
```

---

## 📦 Publishing

### Publish as Single-File EXE

```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:PublishReadyToRun=true /p:IncludeAllContentForSelfExtract=true /p:EnableCompressionInSingleFile=true
```

Output: `bin/Release/net8.0-windows/win-x64/publish/ScannerBridge.exe`

### Publish Settings

The project is pre-configured with all necessary publish settings in `ScannerBridge.csproj`. Simply run:

```bash
dotnet publish -c Release
```

The EXE will be:
- **Single-file** - Everything embedded
- **Self-contained** - No .NET runtime required
- **Portable** - Run from any directory
- **Size**: ~171 MB (includes .NET runtime and dependencies)

---

## 🔍 Troubleshooting

### WebSocket Connection Failed

**Symptom**: Browser console shows "WebSocket connection failed"

**Solutions**:
1. **Check if ScannerBridge.exe is running** - Look for the icon in system tray
2. **URL reservation issue** - Run the EXE once as Administrator (it will prompt automatically)
3. **Port 8765 in use** - Another application might be using the port
4. **Firewall blocking** - Check Windows Firewall settings

**Debug**:
- Check system tray notification for error messages
- Open `example-client.html` to test connection
- Check browser console for detailed error messages

### Scanner Not Detected

**Symptom**: LIST_DEVICES returns empty array

**Solutions**:
1. **Verify scanner drivers** - Check Windows Device Manager
2. **Restart scanner** - Unplug and reconnect USB scanner
3. **Check WIA service** - Ensure Windows Image Acquisition service is running
4. **Try different USB port** - Some ports may not work properly

**Debug**:
- Check console output from ScannerBridge.exe
- Verify scanner appears in Windows Device Manager
- Test scanner with Windows Fax & Scan app

### Published EXE Won't Start Server

**Symptom**: EXE runs but WebSocket server doesn't start

**Solutions**:
1. **URL reservation needed** - The app will prompt automatically on first run
2. **Run as Administrator** - Right-click EXE → "Run as administrator" (once)
3. **Check tray notifications** - Look for error messages in system tray
4. **Check port availability** - Another app might be using port 8765

### Scan Operation Fails

**Symptom**: SCAN command returns error

**Solutions**:
1. **Check scanner status** - Ensure scanner is powered on and connected
2. **Verify device ID** - Use exact device ID from LIST_DEVICES response
3. **Check scan source** - Ensure requested source (Glass/Feeder) is available
4. **Driver issues** - Update scanner drivers from manufacturer website

**Common Errors**:
- `"Feeder/ADF is not supported"` - Scanner doesn't have ADF or it's not available
- `"Scan failed or returned no data"` - Scanner hardware error or timeout
- `"deviceId not found"` - Device ID mismatch or device disconnected

---

## 🤝 Contributing

Contributions are welcome! Please follow these steps:

1. **Fork the repository**
2. **Create a feature branch** (`git checkout -b feature/amazing-feature`)
3. **Commit your changes** (`git commit -m 'Add amazing feature'`)
4. **Push to the branch** (`git push origin feature/amazing-feature`)
5. **Open a Pull Request**

### Development Setup

1. Clone the repository
2. Install .NET 8.0 SDK
3. Open the project in your IDE
4. Build and run: `dotnet run`

### Code Style

- Follow C# coding conventions
- Use meaningful variable names
- Add XML comments for public APIs
- Include error handling for all operations

### Adding New Features

- **TWAIN Support**: See `Implementations/TwainScanner.cs` stub
- **New Protocols**: Implement `IScannerImplementation` interface
- **Enhanced Features**: Extend `ScanParameters` and command protocol

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---

## 🙏 Acknowledgments

- **NTwain** - For TWAIN protocol inspiration (not used in current version)
- **Windows WIA** - For native scanner support
- **.NET Foundation** - For the excellent .NET runtime

---

## 📞 Support

- **Issues**: [GitHub Issues](https://github.com/yourusername/scanner-bridge/issues)
- **Discussions**: [GitHub Discussions](https://github.com/yourusername/scanner-bridge/discussions)
- **Email**: your-email@example.com

---

## 🗺️ Roadmap

- [ ] TWAIN protocol support (stub exists)
- [ ] Multiple image format support (PDF multi-page)
- [ ] Scan job queue
- [ ] Configuration file for custom ports/tokens
- [ ] Logging to file
- [ ] Update notifications
- [ ] Multiple client connection support (with queuing)

---

<div align="center">

**Made with ❤️ for web-based document management**

⭐ Star this repo if you find it useful!

</div>
