using System.Text.Json;
using RemoteControl.Models;

namespace RemoteControl.Services;

public static class HostStorageService
{
    private static readonly string StorageDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RemoteControl");

    private static readonly string HostsFile = Path.Combine(StorageDirectory, "hosts.json");

    public static List<HostEntry> Load()
    {
        try
        {
            if (!File.Exists(HostsFile))
                return [];

            var json = File.ReadAllText(HostsFile);
            return JsonSerializer.Deserialize<List<HostEntry>>(json) ?? [];
        }
        catch (Exception ex)
        {
            Logger.Log($"Failed to load hosts file.\n{ex.Message}");
            return [];
        }
    }

    public static void Save(List<HostEntry> hosts)
    {
        try
        {
            Directory.CreateDirectory(StorageDirectory);
            var json = JsonSerializer.Serialize(hosts, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(HostsFile, json);
        }
        catch (Exception ex)
        {
            Logger.Log($"Failed to save hosts file.\n{ex.Message}");
        }
    }

    public static void Delete()
    {
        try
        {
            if (File.Exists(HostsFile))
                File.Delete(HostsFile);
        }
        catch (Exception ex)
        {
            Logger.Log($"Failed to delete hosts file.\n{ex.Message}");
        }
    }
}
