using System.Text.Json;

namespace TftReview.App;

public sealed class Settings
{
    public string Microphone { get; set; } = "";
    public bool Compatible { get; set; }
    public bool KeepWaiting { get; set; }
    public string RiotId { get; set; } = "";
    public string RiotKey { get; set; } = "";

    public static Settings Load(string path)
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new() : new(); }
        catch (Exception e) when (e is JsonException or IOException) { return new(); }
    }

    public void Save(string path) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, JsonSerializer.Serialize(this)); }
}
