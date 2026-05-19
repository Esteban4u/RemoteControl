using System.Management;

namespace RemoteControl.Services;

public static class RemoteExecutionService
{
    /// <summary>
    /// Executes a command on a remote computer using WMI Win32_Process.Create.
    /// </summary>
    public static void Execute(string hostname, string command)
    {
        try
        {
            using var mgmtClass = new ManagementClass($@"\\{hostname}\root\cimv2:Win32_Process");
            using var inParams = mgmtClass.GetMethodParameters("Create");
            inParams["CommandLine"] = command;
            using var outParams = mgmtClass.InvokeMethod("Create", inParams, null);
        }
        catch (Exception ex)
        {
            Logger.Log($"{hostname}: Failed to create remote process via WMI.\n{ex.Message}");
        }
    }
}
