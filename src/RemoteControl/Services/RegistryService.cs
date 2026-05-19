using Microsoft.Win32;
using System.Net;
using System.Text;

namespace RemoteControl.Services;

public static class RegistryService
{

    // ── VNC Server keys (remote machine) ─────────────────────────────────

    public static void CreateVncServerKeys(string hostname, bool promptUser)
    {
        using var remoteKey = RegistryKey.OpenRemoteBaseKey(RegistryHive.LocalMachine, hostname);
        using var software = remoteKey.OpenSubKey("Software", writable: true)
            ?? throw new InvalidOperationException($"Cannot open HKLM\\Software on {hostname}. Check permissions.");
        using var serverKey = software.CreateSubKey(@"TightVNC\Server");

        // Connection settings
        serverKey.SetValue("RfbPort", 5993, RegistryValueKind.DWord);
        serverKey.SetValue("HttpPort", 5800, RegistryValueKind.DWord);
        serverKey.SetValue("ExtraPorts", "");
        serverKey.SetValue("AcceptRfbConnections", 1, RegistryValueKind.DWord);
        serverKey.SetValue("AcceptHttpConnections", 0, RegistryValueKind.DWord);

        // Authentication — disabled (IP ACL provides access control)
        serverKey.SetValue("UseVncAuthentication", 0, RegistryValueKind.DWord);
        serverKey.SetValue("UseControlAuthentication", 0, RegistryValueKind.DWord);

        // Prompt / timeout settings
        serverKey.SetValue("QueryTimeout", 30, RegistryValueKind.DWord);
        serverKey.SetValue("QueryAcceptOnTimeout", promptUser ? 0 : 1, RegistryValueKind.DWord);

        // Input control
        serverKey.SetValue("LocalInputPriorityTimeout", 3, RegistryValueKind.DWord);
        serverKey.SetValue("LocalInputPriority", 0, RegistryValueKind.DWord);
        serverKey.SetValue("BlockRemoteInput", 0, RegistryValueKind.DWord);
        serverKey.SetValue("BlockLocalInput", 0, RegistryValueKind.DWord);

        // IP access control — restrict to connecting machine only (unless prompting)
        if (!promptUser)
        {
            var localIps = NetworkService.GetLocalIPv4Addresses();
            if (localIps.Length > 0)
            {
                var sb = new StringBuilder();
                foreach (var ip in localIps)
                    sb.AppendFormat("{0}:2,", ip); // 2 = allow
                sb.Remove(sb.Length - 1, 1); // remove trailing comma
                serverKey.SetValue("IpAccessControl", sb.ToString());
            }
            else
            {
                serverKey.SetValue("IpAccessControl", "");
            }
        }
        else
        {
            serverKey.SetValue("IpAccessControl", "");
        }

        // Display / performance
        serverKey.SetValue("DisconnectAction", 0, RegistryValueKind.DWord);
        serverKey.SetValue("LoopbackOnly", 0, RegistryValueKind.DWord);
        serverKey.SetValue("LogLevel", 0, RegistryValueKind.DWord);
        serverKey.SetValue("EnableFileTransfers", 1, RegistryValueKind.DWord);
        serverKey.SetValue("BlankScreen", 0, RegistryValueKind.DWord);
        serverKey.SetValue("RemoveWallpaper", 0, RegistryValueKind.DWord);
        serverKey.SetValue("EnableUrlParams", 0, RegistryValueKind.DWord);
        serverKey.SetValue("AlwaysShared", 0, RegistryValueKind.DWord);
        serverKey.SetValue("NeverShared", 0, RegistryValueKind.DWord);
        serverKey.SetValue("DisconnectClients", 0, RegistryValueKind.DWord);
        serverKey.SetValue("PollingInterval", 1000, RegistryValueKind.DWord);
        serverKey.SetValue("AllowLoopback", 0, RegistryValueKind.DWord);
        serverKey.SetValue("VideoRecognitionInterval", 3000, RegistryValueKind.DWord);
        serverKey.SetValue("GrabTransparentWindows", 1, RegistryValueKind.DWord);
        serverKey.SetValue("SaveLogToAllUsersPath", 0, RegistryValueKind.DWord);
        serverKey.SetValue("RunControlInterface", 0, RegistryValueKind.DWord);
        serverKey.SetValue("VideoClasses", "");
        serverKey.SetValue("UseMirrorDriver", 1, RegistryValueKind.DWord);
    }

    public static void RemoveVncServerKeys(string hostname)
    {
        try
        {
            using var remoteKey = RegistryKey.OpenRemoteBaseKey(RegistryHive.LocalMachine, hostname);
            using var software = remoteKey.OpenSubKey("Software", writable: true);
            if (software == null) return;

            try { software.DeleteSubKey(@"TightVNC\Server", throwOnMissingSubKey: false); } catch { }
            try { software.DeleteSubKey("TightVNC", throwOnMissingSubKey: false); } catch { }
        }
        catch (Exception ex)
        {
            Logger.Log($"{hostname}: Failed to remove VNC Server registry keys.\n{ex.Message}");
        }
    }

    // ── SAS key (remote machine, enables Ctrl+Alt+Del via VNC) ───────────

    public static void CreateSasKey(string hostname)
    {
        using var remoteKey = RegistryKey.OpenRemoteBaseKey(RegistryHive.LocalMachine, hostname);
        using var policyKey = remoteKey.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Policies\System", writable: true)
            ?? throw new InvalidOperationException($"Cannot open Policies\\System key on {hostname}.");
        policyKey.SetValue("SoftwareSASGeneration", 1, RegistryValueKind.DWord);
    }

    public static void DeleteSasKey(string hostname)
    {
        try
        {
            using var remoteKey = RegistryKey.OpenRemoteBaseKey(RegistryHive.LocalMachine, hostname);
            using var policyKey = remoteKey.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Policies\System", writable: true);
            policyKey?.DeleteValue("SoftwareSASGeneration", throwOnMissingValue: false);
        }
        catch (Exception ex)
        {
            Logger.Log($"{hostname}: Failed to delete SAS registry key.\n{ex.Message}");
        }
    }

    // ── 64-bit detection (remote machine) ────────────────────────────────

    public static bool IsRemote64Bit(string hostname)
    {
        // Method 1: Check processor identifier
        try
        {
            using var remoteKey = RegistryKey.OpenRemoteBaseKey(RegistryHive.LocalMachine, hostname);
            using var cpuKey = remoteKey.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            if (cpuKey != null)
            {
                var identifier = cpuKey.GetValue("Identifier")?.ToString() ?? "";
                var lower = identifier.ToLowerInvariant();
                if (lower.Contains("amd64") || lower.Contains("intel64") || lower.Contains("arm64"))
                    return true;
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"{hostname}: CPU identifier check failed: {ex.Message}");
        }

        // Method 2: Check PROCESSOR_ARCHITECTURE environment variable
        try
        {
            using var remoteKey = RegistryKey.OpenRemoteBaseKey(RegistryHive.LocalMachine, hostname);
            using var envKey = remoteKey.OpenSubKey(
                @"System\CurrentControlSet\Control\Session Manager\Environment");
            if (envKey != null)
            {
                var arch = envKey.GetValue("PROCESSOR_ARCHITECTURE")?.ToString() ?? "";
                return arch.Equals("AMD64", StringComparison.OrdinalIgnoreCase) ||
                       arch.Equals("ARM64", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"{hostname}: PROCESSOR_ARCHITECTURE check failed: {ex.Message}");
        }

        return false;
    }

    // ── OS version check (remote machine via WMI) ────────────────────────

    public static bool IsRemoteVistaOrLater(string hostname)
    {
        // All Windows 10/11 machines are Vista+ so this always returns true
        // for the target platforms, but kept for safety with older machines
        try
        {
            var scope = new System.Management.ManagementScope($@"\\{hostname}\root\cimv2");
            scope.Connect();
            var query = new System.Management.ObjectQuery("SELECT Version FROM Win32_OperatingSystem");
            using var searcher = new System.Management.ManagementObjectSearcher(scope, query);
            foreach (var obj in searcher.Get())
            {
                var version = obj["Version"]?.ToString() ?? "";
                if (!string.IsNullOrEmpty(version) && version.Contains('.'))
                {
                    var major = version.Split('.')[0];
                    return int.TryParse(major, out var m) && m >= 6;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"{hostname}: OS version check failed: {ex.Message}");
        }

        return true; // assume modern Windows
    }
}
