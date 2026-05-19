using System.Diagnostics;

namespace RemoteControl.Services;

public sealed class VncConnectionService
{
    private const int VncPort = 5993;
    private const string RemoteTempPath = @"C$\Windows\Temp\RCTEMP";
    private const string RemoteTempLocalPath = @"C:\Windows\Temp\RCTEMP";

    private static readonly string LocalTempPath = Path.Combine(
        Path.GetTempPath(), "RCTEMP");

    // ── Validation ───────────────────────────────────────────────────────

    public async Task<(bool Success, string Error)> ValidateAsync(
        string hostname, IProgress<string> progress)
    {
        progress.Report("Resolving DNS...");
        if (!await NetworkService.IsResolvableAsync(hostname))
            return (false, $"{hostname} doesn't appear to be a device on the network.\n\nPlease check the computer name and try again.");

        progress.Report("Pinging host...");
        if (!await NetworkService.IsPingableAsync(hostname))
            return (false, $"{hostname} is in DNS, but we couldn't ping it...\n\nMaybe the computer is off or doesn't have network connectivity.");

        progress.Report("Checking access...");
        if (!NetworkService.HasAdminAccess(hostname))
            return (false, $"Sorry, but you don't have access to {hostname}.");

        progress.Report("Checking WMI connectivity...");
        if (!NetworkService.IsWmiAccessible(hostname))
            return (false, $"WMI is not accessible on {hostname}.\n\nThe Windows Management Instrumentation service may be disabled.");

        return (true, string.Empty);
    }

    // ── Setup ────────────────────────────────────────────────────────────

    public async Task SetupAsync(string hostname, bool promptUser, IProgress<string> progress)
    {
        // Start Remote Registry and create SAS key (needed for all Win10/11 machines)
        progress.Report("Starting Remote Registry service...");
        RemoteExecutionService.Execute(hostname, "sc start RemoteRegistry");
        await Task.Delay(500);

        progress.Report("Configuring Secure Attention Sequence...");
        RegistryService.CreateSasKey(hostname);

        // Deploy VNC files
        progress.Report("Deploying VNC files...");
        ExtractViewerLocally();
        CopyServerToRemote(hostname);

        // Configure VNC
        progress.Report("Configuring VNC server...");
        RegistryService.CreateVncServerKeys(hostname, promptUser);

        // Install and start VNC service
        progress.Report("Installing VNC service...");
        RemoteExecutionService.Execute(hostname,
            $@"{RemoteTempLocalPath}\tvnserver.exe -install -silent");
        await Task.Delay(500);

        RemoteExecutionService.Execute(hostname,
            "sc config tvnserver start= demand");
        await Task.Delay(500);

        progress.Report("Starting VNC server...");
        RemoteExecutionService.Execute(hostname,
            $@"{RemoteTempLocalPath}\tvnserver.exe -start -silent");
        await Task.Delay(500);

        // Add firewall rule (modern syntax)
        progress.Report("Configuring firewall...");
        RemoteExecutionService.Execute(hostname,
            $"netsh advfirewall firewall add rule name=\"VNC Remote Control\" dir=in action=allow protocol=TCP localport={VncPort}");
        await Task.Delay(500);
    }

    // ── Launch Viewer ────────────────────────────────────────────────────

    public async Task LaunchViewerAndWaitAsync(string hostname, IProgress<string> progress)
    {
        var viewerPath = Path.Combine(LocalTempPath, "tvnviewer.exe");
        if (!File.Exists(viewerPath))
            throw new FileNotFoundException("VNC viewer not found at " + viewerPath);

        progress.Report("Connected — launching viewer...");

        var startInfo = new ProcessStartInfo
        {
            FileName = viewerPath,
            Arguments = $"{hostname}::{VncPort}",
            UseShellExecute = false
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start VNC viewer.");

        EventLogService.LogAccess(hostname, "Connected");

        await process.WaitForExitAsync();

        EventLogService.LogAccess(hostname, "Disconnected");
    }

    // ── Cleanup ──────────────────────────────────────────────────────────

    public async Task CleanupAsync(string hostname, bool cleanRemote, IProgress<string> progress)
    {
        if (cleanRemote)
        {
            // Stop and remove VNC service
            progress.Report("Stopping VNC service...");
            RemoteExecutionService.Execute(hostname,
                $@"{RemoteTempLocalPath}\tvnserver.exe -stop -silent");
            await Task.Delay(1500);

            progress.Report("Removing VNC service...");
            RemoteExecutionService.Execute(hostname,
                $@"{RemoteTempLocalPath}\tvnserver.exe -remove -silent");
            await Task.Delay(2000);

            // Remove server registry keys
            progress.Report("Removing VNC registry keys...");
            RegistryService.RemoveVncServerKeys(hostname);

            // Delete remote files
            progress.Report("Removing remote files...");
            DeleteRemoteFiles(hostname);

            // Restore Remote Registry and SAS key
            progress.Report("Restoring remote machine state...");
            RemoteExecutionService.Execute(hostname, "sc stop RemoteRegistry");
            await Task.Delay(500);
            RegistryService.DeleteSasKey(hostname);

            // Remove firewall rule
            progress.Report("Removing firewall rule...");
            RemoteExecutionService.Execute(hostname,
                "netsh advfirewall firewall delete rule name=\"VNC Remote Control\"");
        }

        // Clean local temp
        progress.Report("Cleaning local temp files...");
        DeleteLocalFiles();
    }

    // ── File operations ──────────────────────────────────────────────────

    private static void ExtractViewerLocally()
    {
        Directory.CreateDirectory(LocalTempPath);
        var viewerDest = Path.Combine(LocalTempPath, "tvnviewer.exe");
        if (!File.Exists(viewerDest))
            ResourceExtractor.Extract("tvnviewer.exe", viewerDest);
    }

    private static void CopyServerToRemote(string hostname)
    {
        var remoteDir = $@"\\{hostname}\{RemoteTempPath}";
        Directory.CreateDirectory(remoteDir);

        var serverDest = Path.Combine(remoteDir, "tvnserver.exe");
        if (!File.Exists(serverDest))
        {
            bool is64 = RegistryService.IsRemote64Bit(hostname);
            var resourceName = is64 ? "tvnserver64.exe" : "tvnserver32.exe";
            ResourceExtractor.Extract(resourceName, serverDest);
        }

        // Deploy screenhooks DLLs
        var hooks32Dest = Path.Combine(remoteDir, "screenhooks32.dll");
        if (!File.Exists(hooks32Dest))
            ResourceExtractor.Extract("screenhooks32.dll", hooks32Dest);

        var hooks64Dest = Path.Combine(remoteDir, "screenhooks64.dll");
        if (!File.Exists(hooks64Dest))
            ResourceExtractor.Extract("screenhooks64.dll", hooks64Dest);
    }

    private static void DeleteRemoteFiles(string hostname)
    {
        var remoteDir = $@"\\{hostname}\{RemoteTempPath}";
        try
        {
            foreach (var file in Directory.GetFiles(remoteDir))
            {
                try { File.Delete(file); } catch { }
            }
            Directory.Delete(remoteDir, recursive: false);
        }
        catch (Exception ex)
        {
            Logger.Log($"{hostname}: Failed to remove remote RCTEMP folder.\n{ex.Message}");
        }
    }

    private static void DeleteLocalFiles()
    {
        try
        {
            if (!Directory.Exists(LocalTempPath)) return;
            foreach (var file in Directory.GetFiles(LocalTempPath))
            {
                try { File.Delete(file); } catch { }
            }
            Directory.Delete(LocalTempPath, recursive: false);
        }
        catch (Exception ex)
        {
            Logger.Log($"Failed to delete local RCTEMP folder.\n{ex.Message}");
        }
    }
}
