using System.Globalization;

namespace TftReview.Core.Hud;

/// <summary>One connected blob of text, resampled to a fixed grid for comparison.</summary>
public sealed record Glyph(int X, int Y, int W, int H, float[] Shape)
{
    public const int GridW = 8, GridH = 12;
    public int Right => X + W;
    public int CenterY => Y + H / 2;
    public float Aspect => (float)W / H;
}

public static class Segmenter
{
    public static List<Glyph> Find(RgbFrame f, int x0, int y0, int w, int h, double level = 0.5, int minContrast = 70)
    {
        x0 = Math.Clamp(x0, 0, f.Width); y0 = Math.Clamp(y0, 0, f.Height);
        w = Math.Min(w, f.Width - x0); h = Math.Min(h, f.Height - y0);
        var found = new List<Glyph>();
        if (w <= 0 || h <= 0) return found;

        var ink = new int[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) ink[y * w + x] = f.Ink(x0 + x, y0 + y);
        var sorted = (int[])ink.Clone();
        Array.Sort(sorted);
        int lo = sorted[sorted.Length / 4], hi = sorted[Math.Max(0, sorted.Length - 1 - sorted.Length / 200)];
        if (hi - lo < minContrast) return found;
        double cut = lo + (hi - lo) * level;

        var seen = new bool[ink.Length];
        var stack = new Stack<int>();
        for (int i = 0; i < ink.Length; i++)
        {
            if (seen[i] || ink[i] < cut) continue;
            int minX = w, maxX = 0, minY = h, maxY = 0;
            seen[i] = true; stack.Push(i);
            while (stack.Count > 0)
            {
                int p = stack.Pop(), px = p % w, py = p / w;
                minX = Math.Min(minX, px); maxX = Math.Max(maxX, px); minY = Math.Min(minY, py); maxY = Math.Max(maxY, py);
                for (int ny = Math.Max(0, py - 1); ny <= Math.Min(h - 1, py + 1); ny++)
                    for (int nx = Math.Max(0, px - 1); nx <= Math.Min(w - 1, px + 1); nx++)
                    {
                        int n = ny * w + nx;
                        if (!seen[n] && ink[n] >= cut) { seen[n] = true; stack.Push(n); }
                    }
            }
            int gw = maxX - minX + 1, gh = maxY - minY + 1;
            found.Add(new Glyph(x0 + minX, y0 + minY, gw, gh, Resample(ink, w, minX, minY, gw, gh, lo, hi)));
        }
        return found.OrderBy(g => g.X).ToList();
    }

    static float[] Resample(int[] ink, int stride, int x, int y, int w, int h, int lo, int hi)
    {
        var v = new float[Glyph.GridW * Glyph.GridH];
        for (int j = 0; j < Glyph.GridH; j++)
            for (int i = 0; i < Glyph.GridW; i++)
            {
                double sx = Math.Clamp((i + 0.5) * w / Glyph.GridW - 0.5, 0, w - 1), sy = Math.Clamp((j + 0.5) * h / Glyph.GridH - 0.5, 0, h - 1);
                int ax = (int)sx, ay = (int)sy, bx = Math.Min(ax + 1, w - 1), by = Math.Min(ay + 1, h - 1);
                double fx = sx - ax, fy = sy - ay;
                double P(int px, int py) => ink[(y + py) * stride + x + px];
                double s = (P(ax, ay) * (1 - fx) + P(bx, ay) * fx) * (1 - fy) + (P(ax, by) * (1 - fx) + P(bx, by) * fx) * fy;
                v[j * Glyph.GridW + i] = (float)Math.Clamp((s - lo) / (hi - lo), 0, 1);
            }
        return v;
    }
}

public sealed class GlyphBook
{
    readonly record struct Entry(string Font, char Char, float Aspect, float[] Shape);
    readonly List<Entry> entries = [];

    public static GlyphBook Default { get; } = Load();

    static GlyphBook Load()
    {
        using var s = typeof(GlyphBook).Assembly.GetManifestResourceStream("glyphs.txt")!;
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }

    /// <summary>Each line: font, character, aspect ratio, then the grid as hexadecimal shades.</summary>
    public static GlyphBook Parse(string text)
    {
        var book = new GlyphBook();
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = line.Split(' ');
            book.entries.Add(new Entry(p[0], p[1][0], float.Parse(p[2], CultureInfo.InvariantCulture),
                p[3].Select(c => Convert.ToInt32(c.ToString(), 16) / 15f).ToArray()));
        }
        return book;
    }

    public static string Format(string font, char c, IReadOnlyCollection<Glyph> samples)
    {
        var mean = new float[Glyph.GridW * Glyph.GridH];
        foreach (var g in samples) for (int i = 0; i < mean.Length; i++) mean[i] += g.Shape[i] / samples.Count;
        return string.Create(CultureInfo.InvariantCulture, $"{font} {c} {samples.Average(g => g.Aspect):F3} ") +
            string.Concat(mean.Select(v => ((int)Math.Round(v * 15)).ToString("x")));
    }

    public (char Char, float Distance) Read(string font, Glyph g)
    {
        var best = ('?', float.MaxValue);
        foreach (var e in entries)
        {
            if (e.Font != font) continue;
            float d = 0;
            for (int i = 0; i < e.Shape.Length; i++) d += Math.Abs(e.Shape[i] - g.Shape[i]);
            d = d / e.Shape.Length + 0.35f * Math.Abs(e.Aspect - g.Aspect);
            if (d < best.Item2) best = (e.Char, d);
        }
        return best;
    }
}
