# API Reference

Complete API documentation for Scanner Bridge WebSocket protocol.

## Connection

**Endpoint:** `ws://127.0.0.1:8765/`

**Protocol:** WebSocket (RFC 6455)

**Authentication:** Token-based (included in each command)

---

## Commands

### LIST_DEVICES

List all available scanner devices.

#### Request

```json
{
  "command": "LIST_DEVICES",
  "token": "scanner-bridge-token-2024"
}
```

#### Response (Success)

```json
{
  "success": true,
  "message": "Found 2 device(s)",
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

#### Response (Error)

```json
{
  "success": false,
  "error": "Authentication failed"
}
```

#### Device Object

| Field | Type | Description |
|-------|------|-------------|
| `id` | string | Unique device identifier (use in SCAN command) |
| `name` | string | Human-readable device name |
| `protocol` | string | Protocol used ("WIA" or "TWAIN") |
| `capabilities` | object | Device capabilities (see below) |

#### Capabilities Object

| Field | Type | Description |
|-------|------|-------------|
| `supportsColor` | boolean | Device supports color scanning |
| `supportsGrayscale` | boolean | Device supports grayscale scanning |
| `supportsBW` | boolean | Device supports black & white scanning |
| `minDpi` | number | Minimum supported DPI |
| `maxDpi` | number | Maximum supported DPI |
| `supportedFormats` | string[] | Supported output formats (e.g., ["PNG", "JPG"]) |

---

### SCAN

Execute a scan operation with the specified device and parameters.

#### Request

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

#### Request Parameters

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `command` | string | Yes | - | Must be "SCAN" |
| `deviceId` | string | Yes | - | Device ID from LIST_DEVICES response |
| `protocol` | string | Yes | - | "WIA" (TWAIN not yet supported) |
| `dpi` | number | No | 300 | Resolution in dots per inch (75-1200) |
| `colorMode` | string | No | "color" | "color", "grayscale", or "bw" |
| `outputFormat` | string | No | "PNG" | "PNG" or "JPG" |
| `scanSource` | string | No | "Glass" | "Glass" (flatbed) or "Feeder" (ADF) |
| `token` | string | Yes | - | Authentication token |

#### Color Mode Values

- `"color"` - Full color scanning (RGB)
- `"grayscale"` - Grayscale scanning
- `"bw"` - Black and white (1-bit)

#### Scan Source Values

- `"Glass"` - Flatbed/glass scanning surface
- `"Feeder"` - Automatic Document Feeder (ADF)

#### Response (JSON - First Message)

```json
{
  "success": true,
  "message": "Scan completed",
  "imageSize": 1234567,
  "format": "PNG"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `success` | boolean | Operation success status |
| `message` | string | Human-readable message |
| `imageSize` | number | Total size of image data in bytes |
| `format` | string | Output format ("PNG" or "JPG") |

#### Response (Binary - Subsequent Messages)

After the JSON response, one or more WebSocket binary frames contain the image data. The total size of all binary frames equals `imageSize` from the JSON response.

**Frame Format:**
- Type: `WebSocketMessageType.Binary`
- Size: Up to 8192 bytes per frame (last frame may be smaller)
- Content: Raw image bytes

**Client Handling:**
1. Receive JSON response with `imageSize`
2. Accumulate binary frames until total size equals `imageSize`
3. Combine all frames into single byte array
4. Create Blob/File from combined data

#### Response (Error)

```json
{
  "success": false,
  "error": "Scan failed or returned no data"
}
```

**Common Errors:**
- `"Authentication failed"` - Invalid token
- `"deviceId and protocol are required"` - Missing required parameters
- `"Scan failed or returned no data"` - Scanner operation failed
- `"Feeder/ADF is not supported"` - Requested scan source unavailable
- `"Device not found"` - Invalid device ID

---

## Message Format

### Text Messages (JSON)

All commands and JSON responses are sent as WebSocket text messages (`WebSocketMessageType.Text`).

**Content-Type:** `application/json` (implied)

**Encoding:** UTF-8

### Binary Messages (Images)

Image data is sent as WebSocket binary messages (`WebSocketMessageType.Binary`).

**Format:** Raw image bytes (PNG or JPG format)

**Transfer:** Chunked (multiple frames if image is large)

---

## Connection Lifecycle

### Connection States

1. **Connecting** - WebSocket handshake in progress
2. **Open** - Connection established, ready for commands
3. **Closing** - Connection closing
4. **Closed** - Connection closed

### Connection Limits

- **Single client**: Only one active connection allowed at a time
- **Localhost only**: Connections from `127.0.0.1` only
- **No reconnection**: Client must reconnect if connection is lost

### Error Handling

- **Connection errors**: Client receives `onerror` event
- **Command errors**: JSON error response with `success: false`
- **Timeout**: Scanner operations timeout after 2 minutes

---

## Example Sequence

### Complete Scan Operation

```
1. Client connects to ws://127.0.0.1:8765/
   ↓
2. Client sends LIST_DEVICES command
   ↓
3. Server responds with device list (JSON)
   ↓
4. Client selects device and sends SCAN command
   ↓
5. Server responds with scan status (JSON)
   {
     "success": true,
     "imageSize": 1234567,
     "format": "PNG"
   }
   ↓
6. Server sends binary image data (one or more frames)
   Frame 1: 8192 bytes
   Frame 2: 8192 bytes
   ...
   Frame N: <8192 bytes (last frame)
   ↓
7. Client combines all frames
   ↓
8. Client displays/uses image
```

---

## Error Codes

### Authentication Errors

- `"Authentication failed"` - Token mismatch

### Command Errors

- `"Unknown command: {command}"` - Invalid command name
- `"Invalid request format"` - Malformed JSON

### Parameter Errors

- `"deviceId and protocol are required"` - Missing required fields
- `"Invalid DPI value"` - DPI out of valid range

### Scanner Errors

- `"Scan failed or returned no data"` - Scanner operation failed
- `"Device not found"` - Invalid device ID
- `"Feeder/ADF is not supported"` - Unavailable scan source
- `"Protocol not supported"` - Invalid protocol value

---

## Best Practices

### Connection Management

- **Reuse connections**: Keep WebSocket open between operations
- **Handle disconnections**: Implement reconnection logic
- **Monitor state**: Check `readyState` before sending commands

### Error Handling

- **Always check `success`**: Verify success before processing data
- **Handle errors gracefully**: Show user-friendly error messages
- **Log errors**: Log errors for debugging

### Performance

- **Batch operations**: If scanning multiple pages, reuse connection
- **Buffer management**: Efficiently handle binary data chunks
- **Memory cleanup**: Release image data after use

### Security

- **Use HTTPS**: In production, serve web app over HTTPS
- **Change token**: Use a unique token in production
- **Validate input**: Validate all user input before sending commands

---

## Rate Limiting

Currently, no rate limiting is implemented. However:
- Single client connection enforces sequential operations
- Scanner operations are inherently slow (hardware-bound)
- Large images may take time to transfer

---

## Versioning

**Current Version:** 1.0.0

API versioning is not yet implemented. Future versions may include:
- Protocol version in handshake
- Backward compatibility support
- Deprecation warnings

---

## Support

For API questions or issues:
- Open an issue on GitHub
- Check existing documentation
- Review example implementations
