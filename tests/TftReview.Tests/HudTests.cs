using System.IO.Compression;
using TftReview.Core;
using TftReview.Core.Hud;

namespace TftReview.Tests;

public class HudTests
{
    static readonly HudReading[] Expected =
    [
        new("1-4", 3, 0, 100, 0, 0), new("2-2", 3, 15, 94, -1, 67), new("2-6", 4, 39, 87, 2, null), new("2-7", 5, 51, 83, -1, 0),
        new("3-2", 5, 93, 83, 1, 20), new("3-2", 6, 51, 81, -1, 78), new("3-5", 6, 59, 63, -2, 90), new("3-6", 7, 42, 41, -4, 2),
        new("4-3", 8, 0, 29, -1, 2), new("5-1", 8, 34, 29, 3, 15), new("5-1", 8, 36, 14, -1, 15), new("5-3", 9, 4, 14, 1, 2),
    ];

    static IEnumerable<RgbFrame> Frames()
    {
        using var z = new GZipStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Data", "hud.bin.gz")), CompressionMode.Decompress);
        for (int i = 0; i < Expected.Length; i++) { var b = new byte[1280 * 720 * 3]; z.ReadExactly(b); yield return new RgbFrame(1280, 720, b); }
    }

    [Fact]
    public void Reads_real_frames()
    {
        var reader = new HudReader(GlyphBook.Default);
        Assert.Equal(Expected, Frames().Select(reader.Read));
    }

    [Fact]
    public void Reads_nothing_from_blank_or_noisy_pictures()
    {
        var reader = new HudReader(GlyphBook.Default);
        Assert.True(reader.Read(new RgbFrame(1280, 720, new byte[1280 * 720 * 3])).IsEmpty);
        var random = new Random(7);
        for (int i = 0; i < 5; i++) { var b = new byte[1280 * 720 * 3]; random.NextBytes(b); Assert.True(reader.Read(new RgbFrame(1280, 720, b)).IsEmpty); }
    }

    static Sample At(double t, string? stage, int gold, int level, int hp, int streak, int xp) => new(t, new(stage, level, gold, hp, streak, xp));

    [Fact]
    public void Groups_rounds_and_finds_the_moments_from_the_first_recorded_game()
    {
        var rounds = Timeline.Build(
        [
            At(0, "3-1", 63, 5, 83, -1, 9), At(10, "3-1", 66, 5, 83, 1, 9),
            At(20, "3-2", 93, 5, 83, 1, 20), At(30, null, 79, 6, 83, 1, 0), At(40, "3-2", 51, 6, 83, 1, 78), At(50, "3-2", 51, 6, 72, -1, 78),
            At(60, "3-3", 61, 6, 72, -1, 84), At(70, "3-3", 48, 6, 72, -1, 84),
            At(80, "3-5", 59, 6, 63, -2, 90), At(90, "3-5", 55, 7, 51, -3, 0),
            At(100, "5-1", 34, 8, 29, 3, 15), At(110, "5-1", 36, 8, 14, -1, 15),
        ]);
        Assert.Equal(["3-1", "3-2", "3-3", "3-5", "5-1"], rounds.Select(r => r.Stage));
        Assert.Equal([true, false, false, false, false], rounds.Select(r => r.Won!.Value));
        Assert.Equal(42, rounds[1].Spent);
        Assert.Equal((5, 6, 11), (rounds[1].Level, rounds[1].LevelEnd, rounds[1].HealthLost));
        var hints = Hints.Find(rounds);
        Assert.Contains(hints, h => h.Round.Stage == "3-2" && h.Mistake == "레벨업");
        Assert.Contains(hints, h => h.Round.Stage == "5-1" && h.Mistake == "경제");
    }

    [Fact]
    public void Single_misreadings_do_not_create_rounds_or_spending()
    {
        var samples = Enumerable.Range(0, 20).Select(i => At(i, i < 10 ? "2-1" : "2-2", 30, 4, 90, 1, 20)).ToList();
        samples[5] = At(5, "7-1", 3, 9, 5, 1, 20);
        var rounds = Timeline.Build(samples);
        Assert.Equal(["2-1", "2-2"], rounds.Select(r => r.Stage));
        Assert.All(rounds, r => Assert.Equal((0, 30, 4), (r.Spent, r.GoldEnd, r.LevelEnd)));
    }
}
