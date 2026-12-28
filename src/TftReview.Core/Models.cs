using System.Text.Json.Serialization;

namespace TftReview.Core;

public sealed class Match
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Played { get; set; } = DateTime.Now;
    public string Deck { get; set; } = "";
    /// <summary>Null until the player enters it, so unfinished entries never skew the statistics.</summary>
    public int? Rank { get; set; }
    public string Style { get; set; } = "";
    public string Goal { get; set; } = "";
    public string Notes { get; set; } = "";
    public string Video { get; set; } = "";
    public string Audio { get; set; } = "";
    public List<Scene> Scenes { get; set; } = [];
    public List<Round> Rounds { get; set; } = [];
    public List<AiReview> Reviews { get; set; } = [];
    public RiotResult? Riot { get; set; }
}

public sealed class Scene
{
    public string Stage { get; set; } = "";
    public string Time { get; set; } = "";
    public string State { get; set; } = "";
    public string Choice { get; set; } = "";
    public string Alternative { get; set; } = "";
    public string Mistake { get; set; } = "";
    public bool FromAi { get; set; }

    [JsonIgnore]
    public bool IsBlank => string.IsNullOrWhiteSpace(Stage + Time + State + Choice + Alternative + Mistake);
}

/// <summary>One round as read from the recording. Unknown values stay null.</summary>
public sealed class Round
{
    public string Stage { get; set; } = "";
    public double Start { get; set; }
    public double End { get; set; }
    public int? Level { get; set; }
    public int? LevelEnd { get; set; }
    public int? Gold { get; set; }
    public int? GoldEnd { get; set; }
    public int Spent { get; set; }
    public int? Health { get; set; }
    public int? HealthEnd { get; set; }
    public int? XpStart { get; set; }
    public int? XpEnd { get; set; }
    public bool? Won { get; set; }

    [JsonIgnore]
    public int HealthLost => Health is { } a && HealthEnd is { } b && a > b ? a - b : 0;
}

public sealed class AiReview
{
    public DateTime Saved { get; set; } = DateTime.Now;
    public string Text { get; set; } = "";
}

public sealed class RiotResult
{
    public string MatchId { get; set; } = "";
    public int Placement { get; set; }
    public int Level { get; set; }
    public int GoldLeft { get; set; }
    public string Patch { get; set; } = "";
    public int Set { get; set; }
    public List<string> Units { get; set; } = [];
    public List<string> Traits { get; set; } = [];
}

public static class Mistakes
{
    public static readonly string[] All = ["경제", "레벨업", "리롤", "아이템", "배치", "덱 선택", "증강", "전투력", "정찰", "기타"];

    /// <summary>Maps free text onto the fixed list so statistics do not split over spelling.</summary>
    public static string Normalize(string? text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0) return "";
        return All.FirstOrDefault(m => t.Replace(" ", "").Contains(m.Replace(" ", ""))) ?? "기타";
    }
}
