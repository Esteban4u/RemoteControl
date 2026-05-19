using System.Text.Json.Serialization;

namespace RemoteControl.Models;

public sealed class HostEntry
{
    [JsonPropertyName("hostname")]
    public string Hostname { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
}
