using System.Diagnostics;
using System.Management;
using System.Text;

namespace RemoteControl.Services;

public static class EventLogService
{
    private const string SourceName = "RemoteControlSrc";
    private const string LogName = "RemoteControl";

    public static void LogAccess(string remoteComputer, string action)
    {
        try
        {
            var creationData = new EventSourceCreationData(SourceName, LogName)
            {
                MachineName = remoteComputer
            };

            if (!EventLog.SourceExists(SourceName, remoteComputer))
                EventLog.CreateEventSource(creationData);

            using var log = new EventLog
            {
                Source = SourceName,
                Log = LogName,
                MachineName = remoteComputer
            };

            var loggedOnUser = GetRemoteLoggedOnUser(remoteComputer);
            var localUser = Environment.UserName;
            var localMachine = Environment.MachineName;

            var sb = new StringBuilder();
            sb.AppendLine($"Who and Where: {localUser} on {localMachine}");
            sb.AppendLine($"Logged on User: {loggedOnUser}");
            sb.AppendLine($"Action: {action}");

            log.WriteEntry(sb.ToString());
        }
        catch (Exception ex)
        {
            Logger.Log($"Could not write event log to {remoteComputer}\n{ex.Message}");
        }
    }

    private static string GetRemoteLoggedOnUser(string hostname)
    {
        try
        {
            var scope = new ManagementScope($@"\\{hostname}\root\cimv2");
            scope.Connect();
            var query = new SelectQuery("Win32_Process");
            using var searcher = new ManagementObjectSearcher(scope, query);

            foreach (ManagementObject process in searcher.Get())
            {
                if (string.Equals(process["Name"]?.ToString(), "explorer.exe",
                    StringComparison.OrdinalIgnoreCase))
                {
                    var outParams = process.InvokeMethod("GetOwner", null, null);
                    if (outParams != null)
                    {
                        var user = outParams["User"]?.ToString();
                        var domain = outParams["Domain"]?.ToString();
                        if (!string.IsNullOrEmpty(user))
                            return string.IsNullOrEmpty(domain) ? user : $@"{domain}\{user}";
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"Could not determine logged-on user on {hostname}: {ex.Message}");
        }

        return "NoUserLoggedIn";
    }
}
