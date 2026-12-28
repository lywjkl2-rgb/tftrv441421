namespace TftReview.Core;

public sealed record Count(string Name, int Value, double Share);

public sealed class Stats
{
    public int Total { get; }
    public int Ranked { get; }
    public double? Average { get; }
    public double? TopFour { get; }
    public double? First { get; }
    public double? RecentAverage { get; }
    public int[] Placements { get; } = new int[8];
    public List<Count> Mistakes { get; }
    public List<(string Deck, int Games, double Average)> Decks { get; }

    public Stats(IReadOnlyCollection<Match> matches)
    {
        Total = matches.Count;
        var ranked = matches.Where(m => m.Rank is not null).OrderByDescending(m => m.Played).ToList();
        Ranked = ranked.Count;
        if (Ranked > 0)
        {
            Average = ranked.Average(m => m.Rank!.Value);
            TopFour = 100.0 * ranked.Count(m => m.Rank <= 4) / Ranked;
            First = 100.0 * ranked.Count(m => m.Rank == 1) / Ranked;
            RecentAverage = ranked.Take(10).Average(m => m.Rank!.Value);
            foreach (var m in ranked) Placements[m.Rank!.Value - 1]++;
        }
        var tags = matches.SelectMany(m => m.Scenes).Where(s => s.Mistake != "").ToList();
        Mistakes = tags.GroupBy(s => s.Mistake).Select(g => new Count(g.Key, g.Count(), 100.0 * g.Count() / tags.Count)).OrderByDescending(c => c.Value).ThenBy(c => c.Name).ToList();
        Decks = ranked.Where(m => m.Deck.Trim() != "").GroupBy(m => m.Deck.Trim()).Select(g => (g.Key, g.Count(), g.Average(m => m.Rank!.Value))).OrderByDescending(d => d.Item2).ThenBy(d => d.Item3).ToList();
    }
}
