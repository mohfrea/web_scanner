using System.Threading;
using ScannerBridge.Services;
using ScannerBridge.TrayIcon;
using ScannerBridge.Utils;
using ScannerBridge.WebSocket;
using System.Windows.Forms;

namespace ScannerBridge;

class Program
{
    private static WebSocketServer? _webSocketServer;
    private static CancellationTokenSource? _cancellationTokenSource;
    private static TrayIconManager? _trayIcon;
    private static Task? _webSocketTask;

    [STAThread]
    static void Main(string[] args)
    {
        // Initialize Windows Forms for system tray
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        _cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = _cancellationTokenSource.Token;

        // Initialize tray icon first
        _trayIcon = new TrayIconManager(cancellationToken);
        
        // Check URL reservation before starting server
        // If reservation is missing and we need admin, this will prompt and restart
        // Note: If it returns false and restarts, this instance will exit
        if (!UrlReservationHelper.EnsureUrlReservation())
        {
            // If we get here and it's false, we might be restarting or need to wait
            // Don't start the server yet - let the restart happen or try anyway
            _trayIcon.ShowNotification(
                "Scanner Bridge", 
                "URL reservation check completed. Starting server...", 
                ToolTipIcon.Info
            );
        }
        
        // Initialize scanner service
        var scannerService = new ScannerService();

        // Initialize WebSocket server
        _webSocketServer = new WebSocketServer(scannerService);
        
        _trayIcon.ShowNotification("Scanner Bridge", "WebSocket server is starting...", ToolTipIcon.Info);
        
        // Start WebSocket server in background task
        _webSocketTask = Task.Run(async () =>
        {
            try
            {
                await _webSocketServer.StartAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("[WebSocket] Server stopped (shutdown requested).");
            }
            catch (InvalidOperationException ex)
            {
                // URL reservation error - show detailed message
                Console.WriteLine($"[WebSocket] Fatal error: {ex.Message}");
                _trayIcon?.ShowNotification(
                    "Scanner Bridge - Permission Required", 
                    "HttpListener requires URL reservation. " +
                    "Right-click ScannerBridge.exe and select 'Run as Administrator' once, " +
                    "or run: netsh http add urlacl url=http://127.0.0.1:8765/ user=Everyone",
                    ToolTipIcon.Error
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WebSocket] Fatal error: {ex.Message}");
                Console.WriteLine($"[WebSocket] Stack trace: {ex.StackTrace}");
                _trayIcon?.ShowNotification(
                    "Scanner Bridge Error", 
                    $"WebSocket server error: {ex.Message}\n" +
                    "Check if port 8765 is available or if URL reservation is required.",
                    ToolTipIcon.Error
                );
            }
        }, cancellationToken);

        // Wait a moment for server to start (on a background thread)
        Task.Run(async () =>
        {
            await Task.Delay(500, cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                _trayIcon?.ShowNotification("Scanner Bridge", "WebSocket server is running on ws://127.0.0.1:8765/", ToolTipIcon.Info);
            }
        });

        // Run Windows Forms message loop (required for system tray)
        // This blocks until Application.Exit() is called
        Application.Run();

        // Cleanup (runs after Application.Exit() is called)
        Shutdown();
    }

    private static void Shutdown()
    {
        try
        {
            _cancellationTokenSource?.Cancel();
            
            // Wait for WebSocket server to stop (with timeout)
            if (_webSocketTask != null)
            {
                _webSocketTask.Wait(TimeSpan.FromSeconds(5));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Shutdown] Error: {ex.Message}");
        }
        finally
        {
            _trayIcon?.Dispose();
            _cancellationTokenSource?.Dispose();
            Console.WriteLine("Scanner Bridge - Exiting...");
        }
    }
}
