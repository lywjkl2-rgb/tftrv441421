namespace TftReview.Core;

/// <summary>Same folders as 1.x, so notes, recorder and launcher carry over.</summary>
public sealed record AppPaths(string Root)
{
    public static AppPaths Default => new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TFTReviewLab"));
    public string Notes => Path.Combine(Root, "Notes");
    public string Settings => Path.Combine(Root, "settings.json");
    public string ActiveFile => Path.Combine(Root, "active.txt");
    public string Launcher => Path.Combine(Root, "ReviewLab.exe");
    public string Versioned(Version v) => Path.Combine(Root, $"Review-{v}.exe");
    public static string Recordings => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "TFT Review Lab");
    public static string Exports => Path.Combine(Recordings, "Exports");
}
