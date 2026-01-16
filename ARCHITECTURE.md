# Architecture Documentation

This document describes the architecture and design decisions for Scanner Bridge.

## Overview

Scanner Bridge is a Windows desktop application that bridges web applications with local scanner hardware. It uses a layered architecture to separate concerns and enable extensibility.

## Architecture Layers

```
┌─────────────────────────────────────┐
│      WebSocket Server Layer         │  ← HTTP/WebSocket communication
├─────────────────────────────────────┤
│      Scanner Service Layer          │  ← Business logic abstraction
├─────────────────────────────────────┤
│   Implementation Layer (WIA)        │  ← Protocol-specific code
├─────────────────────────────────────┤
│   Windows API (COM Interop)         │  ← System integration
└─────────────────────────────────────┘
```

## Components

### 1. WebSocket Server (`WebSocket/WebSocketServer.cs`)

**Responsibilities:**
- Accept WebSocket connections
- Parse JSON commands
- Authenticate clients (token-based)
- Route commands to scanner service
- Send responses (JSON + binary)
- Manage client lifecycle

**Key Features:**
- Single-client connection limit
- Localhost-only binding (`127.0.0.1`)
- Automatic connection cleanup
- Graceful shutdown support

### 2. Scanner Service (`Services/ScannerService.cs`)

**Responsibilities:**
- Coordinate scanner operations
- Manage multiple scanner implementations
- Provide unified interface to WebSocket layer
- Handle protocol selection (WIA, future: TWAIN)

**Design Pattern:** Strategy Pattern

### 3. Scanner Implementations (`Implementations/`)

**WIA Implementation (`WiaScanner.cs`):**
- Enumerates WIA devices
- Configures scan parameters
- Executes scans via COM interop
- Converts images to requested format

**Future: TWAIN Implementation (`TwainScanner.cs`):**
- Stub exists for future implementation
- Will use NTwain library or direct P/Invoke

### 4. System Tray (`TrayIcon/TrayIconManager.cs`)

**Responsibilities:**
- Display system tray icon
- Provide context menu
- Handle user interactions
- Show notifications
- Manage startup registry entry

**Features:**
- Three menu options:
  1. Open Test Page
  2. Run on Startup (toggle)
  3. Exit

### 5. Utilities (`Utils/UrlReservationHelper.cs`)

**Responsibilities:**
- Check URL reservation status
- Create URL reservation (with elevation)
- Handle Windows HttpListener requirements

**Automatic Setup:**
- Checks for existing reservation
- Prompts for admin elevation if needed
- Creates reservation automatically
- Restarts app normally after setup

## Data Flow

### Device Enumeration Flow

```
WebSocket Client
    ↓ (LIST_DEVICES command)
WebSocketServer
    ↓ (route to service)
ScannerService
    ↓ (call implementation)
WiaScanner
    ↓ (enumerate via COM)
Windows WIA API
    ↓ (return device list)
WiaScanner
    ↓ (convert to DeviceInfo)
ScannerService
    ↓ (return List<DeviceInfo>)
WebSocketServer
    ↓ (send JSON response)
WebSocket Client
```

### Scan Execution Flow

```
WebSocket Client
    ↓ (SCAN command + parameters)
WebSocketServer
    ↓ (parse and validate)
ScannerService
    ↓ (convert to ScanParameters)
WiaScanner
    ↓ (configure scanner via COM)
Windows WIA API
    ↓ (execute scan)
WIA Device
    ↓ (return image data)
WiaScanner
    ↓ (convert format, return bytes)
ScannerService
    ↓ (return byte[])
WebSocketServer
    ↓ (send JSON + binary frames)
WebSocket Client
```

## Design Patterns

### Strategy Pattern

Scanner implementations (`WiaScanner`, future `TwainScanner`) implement `IScannerImplementation`, allowing the service layer to switch protocols without changing client code.

```csharp
public interface IScannerImplementation
{
    Task<List<DeviceInfo>> GetDevicesAsync();
    Task<byte[]?> ScanAsync(string deviceId, ScanParameters parameters);
}
```

### Singleton Pattern

- System tray manager is a singleton instance
- WebSocket server maintains single connection limit

### Factory Pattern

Scanner service creates appropriate implementation based on protocol string.

## Error Handling

### Layered Error Handling

1. **Implementation Layer**: Catches hardware errors, COM exceptions
2. **Service Layer**: Validates parameters, handles business logic errors
3. **WebSocket Layer**: Catches communication errors, sends error responses

### Error Response Format

```json
{
  "success": false,
  "error": "Human-readable error message"
}
```

## Security Considerations

### Network Security
- **Localhost-only binding**: Prevents external network access
- **No Internet exposure**: WebSocket only binds to 127.0.0.1

### Authentication
- **Token-based**: All commands require valid token
- **Default token**: Configurable, should be changed in production

### Data Security
- **In-memory processing**: Images stored temporarily in memory
- **No file persistence**: Scanned images not saved to disk
- **Automatic cleanup**: Memory cleared after transfer

## Threading Model

### Main Thread (STA)
- `Program.Main` runs in Single-Threaded Apartment (required for COM)
- Windows Forms message loop runs on main thread

### Background Threads
- WebSocket server runs in background task
- Scanner operations can run asynchronously
- System tray runs on main thread

### Synchronization
- WebSocket client connection uses locks
- State updates are thread-safe
- COM interop must occur on STA thread

## Memory Management

### Image Data
- Scanned images held in memory only
- Binary data streamed directly to WebSocket
- Automatic garbage collection after transfer

### Resource Cleanup
- COM objects properly disposed
- WebSocket connections closed gracefully
- File handles released immediately

## Extensibility Points

### Adding New Protocols

1. Implement `IScannerImplementation`
2. Add to `ScannerService` constructor
3. Update protocol parsing in `WebSocketServer`
4. Test and document

### Adding New Features

- **Commands**: Add new command case in `WebSocketServer.HandleCommandAsync`
- **Tray Options**: Add menu items in `TrayIconManager`
- **Parameters**: Extend `ScanParameters` class

## Performance Considerations

### Single-File EXE
- ~171 MB size includes full .NET runtime
- First startup may be slightly slower (extraction)
- Subsequent starts are fast

### WebSocket Transfer
- Binary frames are efficient (no base64 overhead)
- Chunked transfer for large images
- Client-side buffering for complete images

### COM Interop
- WIA COM objects cached during operation
- Proper disposal prevents memory leaks
- Async operations prevent UI blocking

## Future Enhancements

### Planned Improvements
1. **TWAIN Support**: Complete implementation using reflection or updated library
2. **Configuration File**: YAML/JSON config for ports, tokens, settings
3. **Logging**: File-based logging with rotation
4. **Multiple Clients**: Connection pool with job queue
5. **PDF Support**: Multi-page PDF generation

### Scalability Considerations
- Current design supports single client (by design)
- Future multi-client support would require job queue
- Stateless design allows horizontal scaling (multiple instances)

## Dependencies

### Runtime Dependencies
- .NET 8.0 Windows Runtime
- Windows Image Acquisition (WIA) - Built into Windows
- Windows Forms - For system tray

### NuGet Packages
- `System.Text.Json` (v9.0.0) - JSON serialization
- `System.Drawing.Common` (v9.0.0) - Image processing

### System Requirements
- Windows 10/11 (64-bit)
- Scanner drivers installed
- Administrator privileges (first run only, for URL reservation)

## Testing Strategy

### Unit Testing
- Service layer can be unit tested with mocks
- WebSocket layer can be tested with WebSocket clients
- Implementation layer requires actual hardware

### Integration Testing
- Test with real scanner hardware
- Test with web application clients
- Test error scenarios

### Manual Testing
- HTML test client (`example-client.html`)
- Various scanner types and models
- Different Windows versions
