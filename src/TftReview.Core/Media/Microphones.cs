namespace TftReview.Core.Media;

public static class Microphones
{
    static readonly string[] Virtual = ["steam streaming", "virtual", "cable output", "stereo mix", "스테레오 믹스", "voicemeeter"];
    public static bool IsVirtual(string name) => Virtual.Any(v => name.Contains(v, StringComparison.OrdinalIgnoreCase));

    public static async Task<List<string>> List(Ffmpeg ffmpeg, CancellationToken stop) =>
        Parse(await ffmpeg.Run(["-list_devices", "true", "-f", "dshow", "-i", "dummy"], stop, check: false));

    /// <summary>Real microphones first; devices that only loop back sound go last.</summary>
    public static List<string> Parse(string log)
    {
        var names = new List<string>();
        foreach (var line in log.Split('\n'))
        {
            int a = line.IndexOf('"'), b = line.LastIndexOf('"');
            if (a >= 0 && b > a && line.Contains("(audio)")) names.Add(line[(a + 1)..b]);
        }
        return names.Distinct().OrderBy(IsVirtual).ToList();
    }
}
