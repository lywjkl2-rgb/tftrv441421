using System.Text.Encodings.Web;
using System.Text.Json;

namespace TftReview.Core;

/// <summary>All matches in one JSON file, written atomically with the previous version kept as a backup.</summary>
public sealed class Library
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    readonly string folder;
    bool damaged;

    public List<Match> Matches { get; private set; } = [];
    public string Notice { get; private set; } = "";
    public string FilePath => Path.Combine(folder, "library.json");

    Library(string folder) => this.folder = folder;

    public static Library Open(string folder)
    {
        var lib = new Library(folder);
        if (!File.Exists(lib.FilePath)) { lib.ImportOld(); return lib; }
        if (Parse(File.ReadAllText(lib.FilePath)) is { } ok) { lib.Matches = ok; return lib; }

        lib.damaged = true;
        var backup = lib.FilePath + ".bak";
        if (File.Exists(backup) && Parse(File.ReadAllText(backup)) is { } old)
        {
            lib.Matches = old;
            lib.Notice = $"기록 파일이 손상되어 직전 백업에서 {old.Count}경기를 불러왔습니다.";
        }
        else lib.Notice = "기록 파일이 손상되어 빈 목록으로 시작합니다. 손상된 파일은 기록 폴더에 보관합니다.";
        return lib;
    }

    static List<Match>? Parse(string text)
    {
        try
        {
            var list = JsonSerializer.Deserialize<List<Match>>(text, Json);
            list?.RemoveAll(m => m is null);
            foreach (var m in list ?? [])
            {
                m.Scenes ??= []; m.Rounds ??= []; m.Reviews ??= [];
                if (m.Rank is < 1 or > 8) m.Rank = null;
            }
            return list;
        }
        catch (JsonException) { return null; }
    }

    public void Save()
    {
        Directory.CreateDirectory(folder);
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Matches, Json));
        if (!File.Exists(FilePath)) File.Move(temp, FilePath);
        else if (damaged)
        {
            // Keep the good backup: replacing normally would overwrite it with the damaged file.
            File.Copy(FilePath, Path.Combine(folder, $"library-broken-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json"));
            File.Move(temp, FilePath, true);
        }
        else File.Replace(temp, FilePath, FilePath + ".bak");
        damaged = false;
    }

    /// <summary>Reads the 1.x file once. That file is left untouched so the old version keeps working.</summary>
    void ImportOld()
    {
        var path = Path.Combine(folder, "games.json");
        if (!File.Exists(path)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            foreach (var g in doc.RootElement.EnumerateArray())
            {
                string S(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
                var m = new Match
                {
                    Deck = S(g, "Name"), Style = S(g, "Mode"), Goal = S(g, "Goal"), Notes = S(g, "Notes"), Video = S(g, "Video"), Audio = S(g, "Audio"),
                    Played = DateTime.TryParse(S(g, "Date"), out var d) ? d : DateTime.Today,
                    Rank = g.TryGetProperty("Rank", out var r) && r.TryGetInt32(out int n) && n is >= 1 and <= 8 ? n : null,
                };
                if (g.TryGetProperty("Scenes", out var scenes) && scenes.ValueKind == JsonValueKind.Array)
                    foreach (var s in scenes.EnumerateArray())
                        m.Scenes.Add(new Scene { Stage = S(s, "Stage"), Time = S(s, "Time"), State = S(s, "State"), Choice = S(s, "Choice"), Alternative = S(s, "Alternative"), Mistake = Mistakes.Normalize(S(s, "Tag")) });
                Matches.Add(m);
            }
            if (Matches.Count > 0) Notice = $"이전 버전의 기록 {Matches.Count}경기를 가져왔습니다.";
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            Matches.Clear();
            Notice = "이전 버전의 기록을 읽지 못했습니다. 원본 파일은 그대로 있습니다.";
        }
    }
}
