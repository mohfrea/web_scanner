using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Windows.Forms;

namespace ScannerBridge.TrayIcon;

public class TrayIconManager : IDisposable
{
    private NotifyIcon? _notifyIcon;
    private ToolStripMenuItem? _runOnStartupItem;
    private bool _isDisposed = false;
    private bool _runOnStartup = false;
    private CancellationToken _cancellationToken;
    private const string AppName = "ScannerBridge";
    private const string RegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    public TrayIconManager(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        InitializeTrayIcon();
        CheckStartupStatus();
    }

    private void InitializeTrayIcon()
    {
        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application, // Default icon - can be replaced with custom icon later
            Text = "Scanner Bridge - WebSocket Server Running",
            Visible = true
        };

        // Create context menu
        var contextMenu = new ContextMenuStrip();

        // Option 1: Open Test Page
        var openTestPageItem = new ToolStripMenuItem("Open Test Page");
        openTestPageItem.Click += OpenTestPage_Click;
        contextMenu.Items.Add(openTestPageItem);

        contextMenu.Items.Add(new ToolStripSeparator());

        // Option 2: Run on Startup (toggle)
        _runOnStartupItem = new ToolStripMenuItem("Run on Startup");
        _runOnStartupItem.CheckOnClick = true;
        _runOnStartupItem.Checked = _runOnStartup;
        _runOnStartupItem.Click += RunOnStartup_Click;
        contextMenu.Items.Add(_runOnStartupItem);

        contextMenu.Items.Add(new ToolStripSeparator());

        // Option 3: Exit
        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += Exit_Click;
        contextMenu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = contextMenu;

        // Double-click to open test page
        _notifyIcon.DoubleClick += (sender, e) => OpenTestPage();
    }

    private void OpenTestPage_Click(object? sender, EventArgs e)
    {
        OpenTestPage();
    }

    private void OpenTestPage()
    {
        try
        {
            // Get the path to the HTML file (should be in the same directory as the EXE)
            // Use AppContext.BaseDirectory for single-file apps
            var exeDir = AppContext.BaseDirectory;
            var htmlPath = Path.Combine(exeDir, "example-client.html");

            if (File.Exists(htmlPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = htmlPath,
                    UseShellExecute = true
                });
            }
            else
            {
                // If HTML file doesn't exist, just open the WebSocket URL in browser
                Process.Start(new ProcessStartInfo
                {
                    FileName = "http://localhost:8765/",
                    UseShellExecute = true
                });
                
                // Show notification that HTML file is not found
                _notifyIcon?.ShowBalloonTip(3000, "Scanner Bridge", 
                    "Test page HTML file not found. WebSocket server is running on ws://127.0.0.1:8765/", 
                    ToolTipIcon.Info);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening test page: {ex.Message}", "Error", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RunOnStartup_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripMenuItem item)
        {
            _runOnStartup = item.Checked;
            SetRunOnStartup(_runOnStartup);
            
            _notifyIcon?.ShowBalloonTip(2000, "Scanner Bridge", 
                _runOnStartup ? "Run on Startup enabled" : "Run on Startup disabled", 
                ToolTipIcon.Info);
        }
    }

    private void CheckStartupStatus()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKey, false);
            if (key != null)
            {
                var value = key.GetValue(AppName);
                _runOnStartup = value != null;
                // Update menu item if it exists
                if (_runOnStartupItem != null)
                {
                    _runOnStartupItem.Checked = _runOnStartup;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TrayIcon] Error checking startup status: {ex.Message}");
        }
    }

    private void SetRunOnStartup(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKey, true);
            if (key != null)
            {
                if (enable)
                {
                    // For single-file apps, use Environment.ProcessPath or AppContext.BaseDirectory + exe name
                    var exePath = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "ScannerBridge.exe");
                    key.SetValue(AppName, $"\"{exePath}\"");
                    Console.WriteLine($"[TrayIcon] Added to startup: {exePath}");
                }
                else
                {
                    key.DeleteValue(AppName, false);
                    Console.WriteLine("[TrayIcon] Removed from startup");
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error setting startup option: {ex.Message}", "Error", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            Console.WriteLine($"[TrayIcon] Error setting startup: {ex.Message}");
        }
    }

    private void Exit_Click(object? sender, EventArgs e)
    {
        // Exit the application - this will trigger Program.Shutdown()
        Application.Exit();
    }

    public void ShowNotification(string title, string message, ToolTipIcon icon = ToolTipIcon.Info)
    {
        _notifyIcon?.ShowBalloonTip(3000, title, message, icon);
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            _notifyIcon?.Dispose();
            _isDisposed = true;
        }
    }
}
