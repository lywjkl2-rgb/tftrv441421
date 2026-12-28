using TftReview.Core.Hud;

namespace TftReview.Core;

public readonly record struct Sample(double Time, HudReading Hud);

public static class Timeline
{
    /// <summary>Groups readings into rounds. A value counts only after it was seen twice in a row when sampling is dense.</summary>
    public static List<Round> Build(IReadOnlyList<Sample> samples)
    {
        var rounds = new List<(Round Round, List<Sample> Samples)>();
        bool dense = samples.Count > 1 && samples[1].Time - samples[0].Time < 3;
        int order = 0;
        for (int i = 0; i < samples.Count; i++)
        {
            var s = samples[i];
            if (s.Hud.Stage is { } stage && Order(stage) > order && (!dense || (i + 1 < samples.Count && samples[i + 1].Hud.Stage == stage)))
            {
                order = Order(stage);
                rounds.Add((new Round { Stage = stage, Start = s.Time }, []));
            }
            if (rounds.Count > 0) { rounds[^1].Samples.Add(s); rounds[^1].Round.End = s.Time; }
        }

        var firstStreak = new int?[rounds.Count];
        for (int i = 0; i < rounds.Count; i++)
        {
            var (r, list) = rounds[i];
            var gold = Steady(list, h => h.Gold, dense);
            var level = Steady(list, h => h.Level, dense);
            var health = Steady(list, h => h.Health, dense);
            var xp = Steady(list, h => h.XpPercent, dense);
            var streak = Steady(list, h => h.Streak, dense);
            r.Gold = First(gold); r.GoldEnd = Last(gold);
            r.Level = First(level); r.LevelEnd = Last(level);
            r.Health = First(health); r.HealthEnd = Last(health);
            r.XpStart = First(xp); r.XpEnd = Last(xp);
            for (int k = 1; k < gold.Count; k++) r.Spent += Math.Max(0, gold[k - 1] - gold[k]);
            firstStreak[i] = First(streak);
            if (streak.Count > 1 && streak[^1] != streak[0]) r.Won = streak[^1] > 0;
        }
        for (int i = 0; i + 1 < rounds.Count; i++)
        {
            var (r, _) = rounds[i];
            var next = rounds[i + 1].Round;
            // Damage and streaks sometimes update only once the next round has started.
            if (next.Health is { } h && (r.HealthEnd is null || h < r.HealthEnd)) r.HealthEnd = h;
            // The shared draft (round 4) hides the streak, so look one round further there.
            var after = firstStreak[i + 1] ?? (next.Stage.EndsWith("-4") && i + 2 < rounds.Count ? firstStreak[i + 2] : null);
            if (r.Won is null && firstStreak[i] is { } was && after is { } now && was != now) r.Won = now > 0;
        }
        return rounds.Select(x => x.Round).ToList();
    }

    public static int Order(string stage) => stage.Length == 3 ? (stage[0] - '0') * 10 + (stage[2] - '0') : 0;

    static List<int> Steady(List<Sample> list, Func<HudReading, int?> pick, bool dense)
    {
        var seen = list.Select(s => pick(s.Hud)).Where(v => v is not null).Select(v => v!.Value).ToList();
        var result = new List<int>();
        for (int i = 0; i < seen.Count; i++)
            if (!dense || (i > 0 && seen[i - 1] == seen[i]))
                if (result.Count == 0 || result[^1] != seen[i]) result.Add(seen[i]);
        return result;
    }

    static int? First(List<int> v) => v.Count == 0 ? null : v[0];
    static int? Last(List<int> v) => v.Count == 0 ? null : v[^1];

    public static string Clock(double seconds) => TimeSpan.FromSeconds(seconds).ToString(seconds >= 3600 ? @"h\:mm\:ss" : @"mm\:ss");
}

/// <summary>A moment worth a second look. These are prompts for review, not verdicts.</summary>
public sealed record Hint(Round Round, string Mistake, string Text);

public static class Hints
{
    public static List<Hint> Find(IReadOnlyList<Round> rounds)
    {
        var found = new List<Hint>();
        int losses = 0;
        foreach (var r in rounds)
        {
            if (r.Won == true) losses = 0;
            if (r.Won == false) losses++;
            bool stuck = r.Level is { } l && r.LevelEnd is { } le && r.XpEnd is >= 65;
            if (stuck)
            {
                // A level-up inside the round resets the bar, so everything on it afterwards was bought.
                int bought = r.XpEnd!.Value - (r.LevelEnd > r.Level ? 0 : r.XpStart ?? r.XpEnd.Value);
                if (bought >= 25 && r.Spent >= 8)
                    found.Add(new(r, "레벨업", $"경험치를 {r.XpEnd}%까지 샀지만 {r.LevelEnd}레벨에서 멈췄습니다."));
            }
            if (r.Won != false) continue;
            if (r.Health is <= 35 && r.GoldEnd is >= 30)
                found.Add(new(r, "경제", $"체력 {r.Health}에서 {r.GoldEnd}골드를 남기고 {r.HealthLost} 피해를 입었습니다."));
            else if (losses >= 2 && r.GoldEnd is >= 50)
                found.Add(new(r, "경제", $"{losses}연패 중 {r.GoldEnd}골드를 들고 있었습니다."));
        }
        return found;
    }
}
