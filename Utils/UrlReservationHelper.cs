using System.Diagnostics;
using System.Security.Principal;
using System.Windows.Forms;

namespace ScannerBridge.Utils;

public static class UrlReservationHelper
{
    public static bool EnsureUrlReservation(string url = "http://127.0.0.1:8765/", bool silent = false)
    {
        // Check if URL reservation already exists
        if (CheckUrlReservationExists(url))
        {
            return true;
        }

        // Check if we're running as administrator
        bool isAdmin = IsRunningAsAdministrator();

        // Try to create URL reservation
        if (isAdmin)
        {
            bool created = CreateUrlReservation(url);
            if (created && !silent)
            {
                MessageBox.Show(
                    "URL reservation created successfully.\n\n" +
                    "ScannerBridge can now run without administrator privileges.",
                    "Scanner Bridge - Setup Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            return created;
        }
        else
        {
            // Not running as admin - ask user if they want to create reservation
            if (!silent)
            {
                var result = MessageBox.Show(
                    "Scanner Bridge needs to create a URL reservation to run the WebSocket server.\n\n" +
                    "This only needs to be done once. Would you like to restart as Administrator to create it?\n\n" +
                    "Click 'Yes' to restart with admin privileges, or 'No' to continue anyway (may not work).",
                    "Scanner Bridge - URL Reservation Required",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result == DialogResult.Yes)
                {
                    // Restart as administrator
                    RestartAsAdministrator();
                    return false; // We're restarting, so return false
                }
            }
            
            // User declined or silent mode - try anyway, might work if reservation was created manually
            return false;
        }
    }

    private static bool IsRunningAsAdministrator()
    {
        try
        {
            WindowsIdentity identity = WindowsIdentity.GetCurrent();
            WindowsPrincipal principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    private static bool CheckUrlReservationExists(string url)
    {
        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = "http show urlacl",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(processStartInfo);
            if (process != null)
            {
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                // Check if our URL is in the output
                return output.Contains(url.TrimEnd('/'));
            }
        }
        catch
        {
            // If we can't check, assume it doesn't exist
        }

        return false;
    }

    private static bool CreateUrlReservation(string url)
    {
        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = $"http add urlacl url={url} user=Everyone",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                // Don't use Verb="runas" here - we're already admin at this point
            };

            using var process = Process.Start(processStartInfo);
            if (process != null)
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode == 0)
                {
                    Console.WriteLine("[URL Reservation] Successfully created URL reservation");
                    return true;
                }
                else
                {
                    // Error code 183 means already exists, which is fine
                    if (process.ExitCode == 183 || output.Contains("already exists") || error.Contains("already exists"))
                    {
                        Console.WriteLine("[URL Reservation] URL reservation already exists");
                        return true;
                    }
                    
                    Console.WriteLine($"[URL Reservation] Failed to create reservation. Exit code: {process.ExitCode}");
                    Console.WriteLine($"[URL Reservation] Output: {output}");
                    Console.WriteLine($"[URL Reservation] Error: {error}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[URL Reservation] Error creating reservation: {ex.Message}");
        }

        return false;
    }

    private static void RestartAsAdministrator()
    {
        try
        {
            // Get the current executable path
            var exePath = Environment.ProcessPath ?? 
                         System.Reflection.Assembly.GetExecutingAssembly().Location;
            
            if (string.IsNullOrEmpty(exePath))
            {
                exePath = Process.GetCurrentProcess().MainModule?.FileName;
            }

            if (string.IsNullOrEmpty(exePath))
            {
                MessageBox.Show(
                    "Could not determine executable path. Please restart ScannerBridge.exe manually as Administrator.",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            // Create a temporary script that will:
            // 1. Create the URL reservation
            // 2. Start the app normally (not as admin)
            var tempDir = Path.GetTempPath();
            var scriptPath = Path.Combine(tempDir, "ScannerBridge_SetupUrlReservation.bat");
            
            var scriptContent = $@"@echo off
echo Creating URL reservation for Scanner Bridge...
netsh http add urlacl url=http://127.0.0.1:8765/ user=Everyone
if %ERRORLEVEL% EQU 0 (
    echo URL reservation created successfully!
    timeout /t 1 /nobreak >nul
    echo Starting Scanner Bridge...
    start "" "" ""{exePath}""
) else if %ERRORLEVEL% EQU 183 (
    echo URL reservation already exists. Starting Scanner Bridge...
    start "" "" ""{exePath}""
) else (
    echo Failed to create URL reservation. Error code: %ERRORLEVEL%
    pause
)
";

            File.WriteAllText(scriptPath, scriptContent);

            // Start the script as administrator
            var processStartInfo = new ProcessStartInfo
            {
                FileName = scriptPath,
                UseShellExecute = true,
                Verb = "runas", // Request elevation
                WindowStyle = ProcessWindowStyle.Normal,
            };

            Process.Start(processStartInfo);
            
            // Exit the current instance (we're restarting)
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error restarting as administrator: {ex.Message}\n\n" +
                "Please run ScannerBridge.exe manually as Administrator once to create the URL reservation.",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }
}
