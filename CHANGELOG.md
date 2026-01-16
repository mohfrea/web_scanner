# Changelog

All notable changes to Scanner Bridge will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2024-01-XX

### Added
- Initial release of Scanner Bridge
- WebSocket server implementation (localhost-only, port 8765)
- WIA (Windows Image Acquisition) protocol support
- System tray application with context menu
- Automatic URL reservation setup on first run
- Token-based authentication
- Binary image data transfer via WebSocket
- Device enumeration (LIST_DEVICES command)
- Scan execution (SCAN command) with configurable parameters:
  - DPI (75-1200)
  - Color mode (color, grayscale, black & white)
  - Output format (PNG, JPG)
  - Scan source (Glass/Flatbed, Feeder/ADF)
- Single-file self-contained EXE (~171 MB)
- HTML test client (`example-client.html`)
- Startup management (Run on Windows startup)
- Test page launcher from system tray
- Comprehensive error handling and logging
- Automatic reconnection support
- Support for Windows 10 and 11 (64-bit)

### Security
- Localhost-only WebSocket binding (no external access)
- Token authentication for all commands
- No filesystem or shell access exposed
- Secure binary data transfer

### Documentation
- Complete README with examples
- API reference documentation
- Troubleshooting guide
- Contribution guidelines
- Publishing instructions

## [Unreleased]

### Planned
- TWAIN protocol support
- PDF multi-page scanning
- Configuration file support
- File logging option
- Multiple client connection support
- Update notification system

---

[1.0.0]: https://github.com/yourusername/scanner-bridge/releases/tag/v1.0.0
