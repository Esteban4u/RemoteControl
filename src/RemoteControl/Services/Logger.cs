namespace RemoteControl.Services;

public static class Logger
{
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RemoteControl");

    private static readonly string LogFile = Path.Combine(LogDirectory, "remotecontrol.log");

    public static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            using var writer = new StreamWriter(LogFile, append: true);
            writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]");
            writer.WriteLine(message);
            writer.WriteLine();
        }
        catch
        {
            // Logging should never crash the app
        }
    }
}
