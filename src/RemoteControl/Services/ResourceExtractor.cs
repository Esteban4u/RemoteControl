using System.Reflection;

namespace RemoteControl.Services;

public static class ResourceExtractor
{
    private static readonly Assembly CurrentAssembly = Assembly.GetExecutingAssembly();

    /// <summary>
    /// Extracts an embedded resource to a file on disk.
    /// Returns true if the file was written successfully.
    /// </summary>
    public static bool Extract(string resourceSuffix, string destinationPath)
    {
        var resourceName = CurrentAssembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(resourceSuffix, StringComparison.OrdinalIgnoreCase));

        if (resourceName == null)
        {
            Logger.Log($"Embedded resource not found: {resourceSuffix}");
            return false;
        }

        try
        {
            using var stream = CurrentAssembly.GetManifestResourceStream(resourceName);
            if (stream == null) return false;

            var directory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            using var file = File.Create(destinationPath);
            stream.CopyTo(file);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Log($"Failed to extract resource {resourceSuffix} to {destinationPath}\n{ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Checks if an embedded resource exists.
    /// </summary>
    public static bool Exists(string resourceSuffix)
    {
        return CurrentAssembly.GetManifestResourceNames()
            .Any(n => n.EndsWith(resourceSuffix, StringComparison.OrdinalIgnoreCase));
    }
}
