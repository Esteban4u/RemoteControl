using System.Management;
using System.Net;
using System.Net.NetworkInformation;

namespace RemoteControl.Services;

public static class NetworkService
{
    public static async Task<bool> IsResolvableAsync(string hostname)
    {
        try
        {
            var entry = await Dns.GetHostEntryAsync(hostname);
            return entry.AddressList.Length > 0;
        }
        catch (Exception ex)
        {
            Logger.Log($"DNS resolution failed for {hostname}: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> IsPingableAsync(string hostname)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(hostname, 3000);
            return reply.Status == IPStatus.Success;
        }
        catch (Exception ex)
        {
            Logger.Log($"Ping failed for {hostname}: {ex.Message}");
            return false;
        }
    }

    public static bool HasAdminAccess(string hostname)
    {
        try
        {
            Directory.GetFileSystemEntries($@"\\{hostname}\C$\");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Log($"Admin share access denied for {hostname}: {ex.Message}");
            return false;
        }
    }

    public static bool IsWmiAccessible(string hostname)
    {
        try
        {
            var scope = new ManagementScope($@"\\{hostname}\root\cimv2");
            scope.Connect();
            return true;
        }
        catch (Exception ex)
        {
            Logger.Log($"WMI connection failed for {hostname}: {ex.Message}");
            return false;
        }
    }

    public static string GetResolvedHostName(string hostname)
    {
        try
        {
            var entry = Dns.GetHostEntry(hostname);
            return entry.HostName;
        }
        catch
        {
            return string.Empty;
        }
    }

    public static IPAddress[] GetLocalIPv4Addresses()
    {
        try
        {
            var entry = Dns.GetHostEntry(Dns.GetHostName());
            return entry.AddressList
                .Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                .ToArray();
        }
        catch (Exception ex)
        {
            Logger.Log($"Failed to get local IP addresses: {ex.Message}");
            return [];
        }
    }
}
