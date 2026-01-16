using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ScannerBridge.Models;
using ScannerBridge.Services;
using ScannerBridge.Utils;

namespace ScannerBridge.WebSocket;

public class WebSocketServer
{
    private readonly IScannerService _scannerService;
    private readonly string _authToken;
    private HttpListener? _listener;
    private System.Net.WebSockets.WebSocket? _currentClient;
    private readonly object _clientLock = new object();

    public WebSocketServer(IScannerService scannerService, string? authToken = null)
    {
        _scannerService = scannerService;
        // Default token - should be configurable or generated
        _authToken = authToken ?? "scanner-bridge-token-2024";
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var prefix = "http://127.0.0.1:8765/";
        
        // Ensure URL reservation exists (this will create it if needed)
        try
        {
            if (!UrlReservationHelper.EnsureUrlReservation(prefix))
            {
                Console.WriteLine("[WARN] Could not automatically create URL reservation. Server may not start.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WARN] Error checking URL reservation: {ex.Message}");
        }

        _listener = new HttpListener();
        _listener.Prefixes.Add(prefix);

        try
        {
            _listener.Start();
            Console.WriteLine("WebSocket server started on ws://127.0.0.1:8765/");
            Console.WriteLine($"Auth token: {_authToken}");
        }
        catch (HttpListenerException ex)
        {
            // HttpListenerException usually means URL reservation issue
            if (ex.ErrorCode == 5) // Access denied
            {
                Console.WriteLine("[ERROR] Access denied: HttpListener requires URL reservation or administrator privileges.");
                Console.WriteLine("[ERROR] To fix this, run one of the following commands as Administrator:");
                Console.WriteLine($"[ERROR] netsh http add urlacl url={prefix} user=Everyone");
                Console.WriteLine($"[ERROR] OR: netsh http add urlacl url={prefix} user={Environment.UserName}");
                throw new InvalidOperationException(
                    "HttpListener requires URL reservation. " +
                    "Please run as Administrator or execute: " +
                    $"netsh http add urlacl url={prefix} user=Everyone",
                    ex
                );
            }
            else if (ex.ErrorCode == 183) // Already exists
            {
                // URL already reserved, try starting again
                Console.WriteLine("[WARN] URL reservation conflict, attempting to start anyway...");
                try
                {
                    _listener.Stop();
                    _listener = new HttpListener();
                    _listener.Prefixes.Add(prefix);
                    _listener.Start();
                    Console.WriteLine("WebSocket server started on ws://127.0.0.1:8765/");
                    Console.WriteLine($"Auth token: {_authToken}");
                }
                catch (Exception ex2)
                {
                    Console.WriteLine($"[ERROR] Failed to start HttpListener: {ex2.Message}");
                    throw;
                }
            }
            else
            {
                Console.WriteLine($"[ERROR] HttpListener error (Code: {ex.ErrorCode}): {ex.Message}");
                throw;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Failed to start WebSocket server: {ex.Message}");
            throw;
        }

        // Register cancellation handler to stop the listener
        cancellationToken.Register(() =>
        {
            Console.WriteLine("\nStopping WebSocket server...");
            try
            {
                _listener?.Stop();
            }
            catch { }
        });

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // GetContextAsync doesn't support cancellation token directly,
                // but stopping the listener will cause it to throw
                var context = await _listener.GetContextAsync();
                
                if (cancellationToken.IsCancellationRequested)
                {
                    context.Response.StatusCode = 503;
                    context.Response.Close();
                    break;
                }
                
                if (context.Request.IsWebSocketRequest)
                {
                    _ = Task.Run(() => HandleWebSocketClientAsync(context, cancellationToken), cancellationToken);
                }
                else
                {
                    context.Response.StatusCode = 400;
                    context.Response.Close();
                }
            }
            catch (HttpListenerException ex) when (ex.ErrorCode == 995 || cancellationToken.IsCancellationRequested)
            {
                // Operation aborted or cancellation requested
                Console.WriteLine("HttpListener stopped.");
                break;
            }
            catch (ObjectDisposedException)
            {
                // Listener was disposed, exit gracefully
                break;
            }
            catch (Exception ex)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    Console.WriteLine($"Error accepting connection: {ex.Message}");
                }
                else
                {
                    break;
                }
            }
        }

        // Cleanup
        try
        {
            _listener?.Stop();
            _listener?.Close();
        }
        catch { }
        
        Console.WriteLine("WebSocket server stopped.");
    }

    private async Task HandleWebSocketClientAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        WebSocketContext? wsContext = null;
        System.Net.WebSockets.WebSocket? ws = null;

        try
        {
            // Check if we already have a client
            lock (_clientLock)
            {
                if (_currentClient != null && _currentClient.State == WebSocketState.Open)
                {
                    context.Response.StatusCode = 503; // Service Unavailable
                    context.Response.Close();
                    return;
                }
            }

            wsContext = await context.AcceptWebSocketAsync(null);
            ws = wsContext.WebSocket;

            lock (_clientLock)
            {
                _currentClient = ws;
            }

            Console.WriteLine("Client connected");

            await ProcessMessagesAsync(ws, cancellationToken);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"WebSocket error: {ex.Message}");
        }
        finally
        {
            lock (_clientLock)
            {
                if (_currentClient == ws)
                {
                    _currentClient = null;
                }
            }

            if (ws != null && ws.State == WebSocketState.Open)
            {
                try
                {
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", cancellationToken);
                }
                catch { }
            }

            Console.WriteLine("Client disconnected");
        }
    }

    private async Task ProcessMessagesAsync(System.Net.WebSockets.WebSocket ws, CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];

        while (ws.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closed", cancellationToken);
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    await HandleCommandAsync(ws, message, cancellationToken);
                }
                else if (result.MessageType == WebSocketMessageType.Binary)
                {
                    // Binary messages not expected from client
                    await SendErrorAsync(ws, "Binary messages not supported from client", cancellationToken);
                }
            }
            catch (WebSocketException ex)
            {
                Console.WriteLine($"WebSocket exception: {ex.Message}");
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing message: {ex.Message}");
                await SendErrorAsync(ws, $"Error: {ex.Message}", cancellationToken);
            }
        }
    }

    private async Task HandleCommandAsync(System.Net.WebSockets.WebSocket ws, string message, CancellationToken cancellationToken)
    {
        try
        {
            var request = JsonSerializer.Deserialize<ScanRequest>(message);
            if (request == null)
            {
                await SendErrorAsync(ws, "Invalid request format", cancellationToken);
                return;
            }

            // Authenticate
            if (request.Token != _authToken)
            {
                await SendErrorAsync(ws, "Authentication failed", cancellationToken);
                return;
            }

            var response = new ScanResponse();

            switch (request.Command.ToUpperInvariant())
            {
                case "LIST_DEVICES":
                    Console.WriteLine("[WebSocket] Received LIST_DEVICES command");
                    try
                    {
                        var devices = await _scannerService.GetDevicesAsync();
                        response.Success = true;
                        response.Data = devices;
                        response.Message = $"Found {devices.Count} device(s)";
                        Console.WriteLine($"[WebSocket] Sending response: {devices.Count} device(s)");
                        await SendJsonResponseAsync(ws, response, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[WebSocket] Error in LIST_DEVICES: {ex.Message}");
                        Console.WriteLine($"[WebSocket] Stack trace: {ex.StackTrace}");
                        await SendErrorAsync(ws, $"Failed to enumerate devices: {ex.Message}", cancellationToken);
                    }
                    break;

                case "SCAN":
                    if (string.IsNullOrEmpty(request.DeviceId) || string.IsNullOrEmpty(request.Protocol))
                    {
                        await SendErrorAsync(ws, "deviceId and protocol are required", cancellationToken);
                        return;
                    }

                    var parameters = new ScanParameters
                    {
                        Dpi = request.Dpi ?? 300,
                        ColorMode = ParseColorMode(request.ColorMode),
                        OutputFormat = ParseOutputFormat(request.OutputFormat),
                        ScanSource = ParseScanSource(request.ScanSource)
                    };

                    var imageData = await _scannerService.ScanAsync(request.DeviceId, request.Protocol, parameters);
                    
                    if (imageData == null || imageData.Length == 0)
                    {
                        await SendErrorAsync(ws, "Scan failed or returned no data", cancellationToken);
                        return;
                    }

                    // Send success response first
                    response.Success = true;
                    response.Message = "Scan completed";
                    response.ImageSize = imageData.Length;
                    response.Format = request.OutputFormat?.ToUpperInvariant() ?? "PNG";
                    await SendJsonResponseAsync(ws, response, cancellationToken);

                    // Then send binary image data
                    await SendBinaryDataAsync(ws, imageData, cancellationToken);
                    break;

                default:
                    await SendErrorAsync(ws, $"Unknown command: {request.Command}", cancellationToken);
                    break;
            }
        }
        catch (JsonException ex)
        {
            await SendErrorAsync(ws, $"JSON parse error: {ex.Message}", cancellationToken);
        }
        catch (Exception ex)
        {
            await SendErrorAsync(ws, $"Error: {ex.Message}", cancellationToken);
        }
    }

    private async Task SendJsonResponseAsync(System.Net.WebSockets.WebSocket ws, ScanResponse response, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(response);
        var bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
    }

    private async Task SendBinaryDataAsync(System.Net.WebSockets.WebSocket ws, byte[] data, CancellationToken cancellationToken)
    {
        // Send in chunks if data is large
        const int chunkSize = 8192;
        int offset = 0;

        while (offset < data.Length)
        {
            int count = Math.Min(chunkSize, data.Length - offset);
            bool isLastChunk = (offset + count) >= data.Length;

            await ws.SendAsync(
                new ArraySegment<byte>(data, offset, count),
                WebSocketMessageType.Binary,
                isLastChunk,
                cancellationToken
            );

            offset += count;
        }
    }

    private async Task SendErrorAsync(System.Net.WebSockets.WebSocket ws, string error, CancellationToken cancellationToken)
    {
        var response = new ScanResponse
        {
            Success = false,
            Error = error
        };
        await SendJsonResponseAsync(ws, response, cancellationToken);
    }

    private static ColorMode ParseColorMode(string? mode)
    {
        return mode?.ToUpperInvariant() switch
        {
            "GRAYSCALE" => ColorMode.Grayscale,
            "BW" or "BLACKWHITE" or "MONOCHROME" => ColorMode.BW,
            _ => ColorMode.Color
        };
    }

    private static OutputFormat ParseOutputFormat(string? format)
    {
        return format?.ToUpperInvariant() switch
        {
            "JPG" or "JPEG" => OutputFormat.JPG,
            "PDF" => OutputFormat.PDF,
            _ => OutputFormat.PNG
        };
    }

    private static ScanSource ParseScanSource(string? source)
    {
        return source?.ToUpperInvariant() switch
        {
            "FEEDER" or "ADF" or "DOCUMENTFEEDER" => ScanSource.Feeder,
            _ => ScanSource.Glass
        };
    }
}
