# Contributing to Scanner Bridge

Thank you for your interest in contributing to Scanner Bridge! This document provides guidelines and instructions for contributing.

## Code of Conduct

- Be respectful and considerate of others
- Welcome newcomers and help them learn
- Focus on constructive feedback
- Maintain a positive and inclusive environment

## How to Contribute

### Reporting Bugs

1. **Check existing issues** - Make sure the bug hasn't already been reported
2. **Create a new issue** - Use the bug report template
3. **Provide details**:
   - Steps to reproduce
   - Expected vs actual behavior
   - System information (Windows version, .NET version)
   - Error messages or logs
   - Screenshots if applicable

### Suggesting Features

1. **Check existing issues** - See if the feature has been suggested
2. **Create a feature request** - Use the feature request template
3. **Explain the use case** - Why would this feature be useful?
4. **Consider alternatives** - Have you explored workarounds?

### Pull Requests

1. **Fork the repository**
2. **Create a feature branch** from `main`:
   ```bash
   git checkout -b feature/my-feature
   ```
3. **Make your changes**:
   - Follow the existing code style
   - Add comments for complex logic
   - Update documentation if needed
   - Add tests if applicable
4. **Test thoroughly**:
   - Test on Windows 10 and 11 if possible
   - Test with different scanners if available
   - Verify no regressions
5. **Commit your changes**:
   ```bash
   git commit -m "Add: description of feature"
   ```
6. **Push to your fork**:
   ```bash
   git push origin feature/my-feature
   ```
7. **Open a Pull Request**:
   - Use a clear title and description
   - Reference related issues
   - Wait for review and feedback

## Development Setup

### Prerequisites

- .NET 8.0 SDK
- Windows 10/11 (64-bit)
- Visual Studio 2022 or VS Code
- Git

### Getting Started

```bash
# Clone your fork
git clone https://github.com/yourusername/scanner-bridge.git
cd scanner-bridge

# Build the project
dotnet build

# Run the application
dotnet run
```

### Project Structure

```
ScannerBridge/
├── Models/              # Data models
├── Services/            # Service interfaces and implementations
├── Implementations/     # Scanner protocol implementations
│   ├── WiaScanner.cs    # WIA implementation
│   └── TwainScanner.cs  # TWAIN stub (future)
├── WebSocket/           # WebSocket server
├── TrayIcon/            # System tray functionality
├── Utils/               # Utility classes
└── Program.cs           # Entry point
```

## Coding Standards

### C# Style Guidelines

- Use meaningful variable and method names
- Follow C# naming conventions:
  - `PascalCase` for public members
  - `camelCase` for private fields and local variables
  - `_camelCase` for private instance fields
- Add XML comments for public APIs
- Use `var` when type is obvious
- Keep methods focused and single-purpose
- Handle exceptions appropriately

### Code Formatting

- Use 4 spaces for indentation (Visual Studio default)
- Add blank lines between logical sections
- Use braces for all control structures
- Keep line length reasonable (120 characters max)

### Example

```csharp
/// <summary>
/// Scans a document using the specified device and parameters.
/// </summary>
/// <param name="deviceId">The unique identifier of the scanner device</param>
/// <param name="parameters">Scan configuration parameters</param>
/// <returns>Scanned image data as byte array, or null if scan failed</returns>
/// <exception cref="InvalidOperationException">Thrown when device is not available</exception>
public async Task<byte[]?> ScanAsync(string deviceId, ScanParameters parameters)
{
    if (string.IsNullOrEmpty(deviceId))
    {
        throw new ArgumentException("Device ID cannot be null or empty", nameof(deviceId));
    }

    try
    {
        // Implementation
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error scanning: {ex.Message}");
        throw;
    }
}
```

## Testing

### Manual Testing

Before submitting a PR, test:
- Scanner detection works correctly
- Scanning with different parameters (DPI, color mode, source)
- WebSocket connection handling
- System tray functionality
- Error handling and edge cases

### Test Checklist

- [ ] Application starts and runs in system tray
- [ ] WebSocket server starts successfully
- [ ] Devices are detected correctly
- [ ] Scanning works with default parameters
- [ ] Scanning works with custom parameters
- [ ] Error messages are clear and helpful
- [ ] Application closes cleanly

## Documentation

### Code Documentation

- Add XML comments for public classes, methods, and properties
- Explain complex algorithms or business logic
- Document parameter requirements and constraints
- Note any side effects or important behaviors

### README Updates

- Update README.md for new features
- Add examples for new functionality
- Update API documentation
- Keep troubleshooting section current

## Areas for Contribution

### High Priority

- **TWAIN Protocol Implementation** - Complete the TWAIN support stub
- **Error Handling** - Improve error messages and recovery
- **Configuration File** - Add config file support for custom ports/tokens
- **Logging** - Add file logging option

### Medium Priority

- **PDF Multi-page Support** - Scan multiple pages into single PDF
- **Scan Queue** - Support queuing multiple scan jobs
- **Connection Pooling** - Support multiple client connections
- **Update Notifications** - Check for updates automatically

### Low Priority

- **UI Improvements** - Enhanced system tray menu
- **Performance Optimization** - Reduce memory usage
- **Code Refactoring** - Improve code organization
- **Additional Examples** - More integration examples

## Questions?

- Open an issue for general questions
- Check existing issues and discussions
- Review the documentation

Thank you for contributing to Scanner Bridge! 🎉
