# Publishing Scanner Bridge as Single-File EXE

## Prerequisites

- .NET 8.0 SDK installed
- Windows 10/11 (64-bit)

## Build Commands

### Debug Build
```bash
dotnet build
```

### Release Build
```bash
dotnet build -c Release
```

### Publish as Single-File Self-Contained EXE
```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

### Publish as Single Portable EXE (Recommended)
This creates a single portable EXE file with everything embedded:
```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:PublishReadyToRun=true /p:IncludeAllContentForSelfExtract=true /p:EnableCompressionInSingleFile=true
```

Or simply use:
```bash
dotnet publish -c Release
```
(The settings are already configured in the .csproj file)

## Output Location

The published executable will be located at:
```
bin/Release/net8.0-windows/win-x64/publish/ScannerBridge.exe
```

## File Size

The single-file EXE will be approximately:
- **Without ReadyToRun**: ~50-70 MB
- **With ReadyToRun**: ~60-80 MB

This includes the entire .NET runtime and all dependencies.

## Distribution

You can distribute the `ScannerBridge.exe` file standalone - no installation required. Users just need to:
1. Run the EXE
2. Ensure scanner drivers are installed
3. Connect from web application to `ws://127.0.0.1:8765`

## Advanced Options

### Trim Unused Code (Smaller Size)
```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=true
```

**Warning**: Trimming may cause issues with reflection-based code (like COM interop for WIA). Test thoroughly.

### Enable Native AOT (Experimental)
Not recommended for this project due to COM interop requirements.

## Troubleshooting

### "Port already in use" error
- Another instance might be running
- Check Task Manager for `ScannerBridge.exe`
- Change port in `WebSocketServer.cs` if needed

### Scanner not detected
- Ensure scanner drivers are installed
- Check Windows Device Manager
- Try both TWAIN and WIA protocols

### COM errors with WIA
- Ensure Windows Image Acquisition (WIA) service is running
- Some scanners may only support TWAIN
