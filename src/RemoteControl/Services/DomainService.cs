using System.Runtime.InteropServices;

namespace RemoteControl.Services;

public enum JoinStatus
{
    Unknown = 0,
    UnJoined = 1,
    Workgroup = 2,
    Domain = 3
}

public static class DomainService
{
    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetGetJoinInformation(
        string? computerName, out IntPtr buffer, out JoinStatus status);

    [DllImport("netapi32.dll")]
    private static extern int NetApiBufferFree(IntPtr buffer);

    public static bool IsDomainJoined()
    {
        try
        {
            int result = NetGetJoinInformation(null, out var buffer, out var status);
            if (result == 0)
            {
                NetApiBufferFree(buffer);
                return status == JoinStatus.Domain;
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"Domain join check failed: {ex.Message}");
        }

        return false;
    }

    public static string GetDomainName()
    {
        try
        {
            int result = NetGetJoinInformation(null, out var buffer, out var status);
            if (result == 0)
            {
                var name = Marshal.PtrToStringUni(buffer) ?? string.Empty;
                NetApiBufferFree(buffer);
                return name;
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"Domain name lookup failed: {ex.Message}");
        }

        return string.Empty;
    }
}
