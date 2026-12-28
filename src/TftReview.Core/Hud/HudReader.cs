namespace TftReview.Core.Hud;

/// <summary>What the game showed at one moment. Null means the value was hidden or not readable.</summary>
public sealed record HudReading(string? Stage, int? Level, int? Gold, int? Health, int? Streak, int? XpPercent)
{
    public bool IsEmpty => Stage is null && Level is null && Gold is null && Health is null;
}

/// <summary>Reads fixed interface positions. Coordinates assume 720 pixels of height and any aspect ratio.</summary>
public sealed class HudReader(GlyphBook book)
{
    const float Limit = 0.26f;

    public HudReading Read(RgbFrame f)
    {
        if (f.Height != 720) throw new ArgumentException("Frame height must be 720.", nameof(f));
        int middle = f.Width / 2;
        int? level = Level(f, middle);
        return new HudReading(Stage(f, middle), level, Gold(f, middle), Health(f), Streak(f, middle),
            level is null ? null : Experience(f, middle));
    }

    static bool DigitShaped(Glyph g) => g.H is >= 10 and <= 13 && g.W is >= 3 and <= 10;

    /// <summary>The gold, level, streak and health glyphs used to build the glyph book.</summary>
    public static List<Glyph> Digits(RgbFrame f, string field)
    {
        int m = f.Width / 2;
        var (x, y, w, h) = field switch
        {
            "stage" => (m - 150, 2, 95, 20),
            "level" => (m - 456, 586, 40, 20),
            "gold" => (m - 22, 588, 45, 22),
            "streak" => (m + 72, 584, 24, 20),
            _ => throw new ArgumentException(field),
        };
        // Menus dim the stage bar but it stays legible.
        return Segmenter.Find(f, x, y, w, h, minContrast: field == "stage" ? 35 : 70).Where(DigitShaped).ToList();
    }

    int? Number(IEnumerable<Glyph> glyphs, int maxDigits, out float worst)
    {
        worst = 0;
        int value = 0, count = 0;
        Glyph? last = null;
        foreach (var g in glyphs)
        {
            if (last is not null && g.X - last.Right > 5) return null;
            var (c, d) = book.Read("hud", g);
            if (d > Limit || ++count > maxDigits) return null;
            worst = Math.Max(worst, d);
            value = value * 10 + (c - '0');
            last = g;
        }
        return count == 0 ? null : value;
    }

    string? Stage(RgbFrame f, int m)
    {
        var d = Digits(f, "stage");
        if (d.Count < 2) return null;
        var pair = d.TakeLast(2).ToArray();
        // The dash is too thin to survive the size filter, so the gap between the digits stands in for it.
        if (pair[1].X - pair[0].Right is < 4 or > 11) return null;
        var (a, da) = book.Read("hud", pair[0]);
        var (b, db) = book.Read("hud", pair[1]);
        if (da > Limit || db > Limit || a is < '1' or > '9' || b is < '1' or > '7') return null;
        return $"{a}-{b}";
    }

    int? Level(RgbFrame f, int m)
    {
        var d = Digits(f, "level");
        if (d.Count == 0 || d[0].X > m - 446) return null;
        var (a, da) = book.Read("hud", d[0]);
        if (da > Limit) return null;
        if (a == '1' && d.Count > 1 && d[1].X - d[0].Right <= 3 && book.Read("hud", d[1]) is { Char: '0', Distance: <= Limit }) return 10;
        return a - '0' is var n and >= 1 ? n : null;
    }

    int? Gold(RgbFrame f, int m) => Number(Digits(f, "gold"), 3, out _);

    int? Streak(RgbFrame f, int m)
    {
        var n = Number(Digits(f, "streak"), 2, out _);
        if (n is null or 0) return n;
        // The flame beside the number is orange for wins and blue for losses.
        long red = 0, blue = 0;
        for (int y = 585; y < 605; y++) for (int x = m + 50; x < m + 66; x++) { var p = f.At(x, y); red += p.R; blue += p.B; }
        return red > blue ? n : -n;
    }

    /// <summary>The player's own health is drawn larger than everyone else's, at a height that follows the ranking.</summary>
    int? Health(RgbFrame f)
    {
        (int Value, float Worst)? best = null;
        for (int y = 84; y < 560; y += 12)
        {
            var rows = Segmenter.Find(f, f.Width - 90, y, 32, 26, 0.55).Where(g => g.H is >= 10 and <= 13 && g.W is >= 3 and <= 10 && g.Y > y && g.Y + g.H < y + 26).ToList();
            if (rows.Count is 0 or > 3 || rows.Max(g => g.Y) - rows.Min(g => g.Y) > 1) continue;
            // The number is centred, so an off-centre result means a digit went missing.
            if (Math.Abs((rows[0].X + rows[^1].Right) / 2.0 - (f.Width - 73)) > 2.5) continue;
            if (Number(rows, 3, out float worst) is { } v and <= 200 && (best is null || worst < best.Value.Worst)) best = (v, worst);
        }
        return best?.Value;
    }

    static int? Experience(RgbFrame f, int m)
    {
        // Menus dim the whole interface; the bar is unreadable then.
        int brightest = 0;
        for (int y = 588; y < 604; y++) for (int x = m - 456; x < m - 416; x++) brightest = Math.Max(brightest, f.Ink(x, y));
        if (brightest < 150) return null;
        int x0 = m - 453, x1 = m - 331, best = 0;
        for (int y = 606; y < 614; y++)
        {
            int end = 0;
            for (int x = x0; x < x1; x++) { var p = f.At(x, y); if (p.G > 150 && p.B > 150 && p.G - p.R > 25) end = x - x0 + 1; }
            best = Math.Max(best, end);
        }
        return (int)Math.Round(best * 100.0 / (x1 - x0));
    }
}
