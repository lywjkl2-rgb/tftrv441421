using System.IO.Compression;
using TftReview.Core;
using TftReview.Core.Media;

namespace TftReview.Tests;

/// <summary>Needs an encoder: set TEST_ENGINE, or have ffmpeg on the path. Skipped silently otherwise.</summary>
public sealed class MediaTests : IDisposable
{
    readonly string folder = Directory.CreateTempSubdirectory("tft %d ").FullName;
    readonly Ffmpeg? ffmpeg = Find();
    public void Dispose() => Directory.Delete(folder, true);

    static Ffmpeg? Find()
    {
        if (Environment.GetEnvironmentVariable("TEST_ENGINE") is { Length: > 0 } set) return new Ffmpeg(set);
        var name = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Select(p => Path.Combine(p, name)).Where(File.Exists).Select(p => new Ffmpeg(p)).FirstOrDefault();
    }

    async Task<string> Video(bool sound)
    {
        var file = Path.Combine(folder, sound ? "a.mp4" : "b.mp4");
        List<string> args = ["-v", "error", "-f", "lavfi", "-i", "testsrc2=size=1600x900:rate=15"];
        if (sound) args.AddRange(["-f", "lavfi", "-i", "sine=frequency=400"]);
        args.AddRange(["-t", "3", "-pix_fmt", "yuv420p", "-c:v", "libx264", "-preset", "ultrafast", file]);
        await ffmpeg!.Run(args, default);
        return file;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Makes_a_review_zip(bool all)
    {
        if (ffmpeg is null) return;
        var m = new Match { Video = await Video(all), Rank = 2, Rounds = [new() { Stage = "1-1", Start = 0 }, new() { Stage = "1-2", Start = 2 }] };
        var zip = await ReviewZip.Create(ffmpeg, m, folder, new(1, true, all), null, default);
        Assert.Equal((3, all), (zip.Frames, zip.Voice));
        using var z = ZipFile.OpenRead(zip.File);
        Assert.NotNull(z.GetEntry("요청.md"));
        Assert.NotNull(z.GetEntry("rounds.csv"));
        Assert.Equal(all, z.GetEntry("결과.txt") is not null);
        using var r = new StreamReader(z.GetEntry("timeline.csv")!.Open());
        Assert.EndsWith(",1-2", r.ReadToEnd().TrimEnd());
        Assert.Empty(Directory.GetDirectories(folder));
    }

    [Fact]
    public async Task Reads_video_without_a_game_as_no_rounds_and_returns_a_still()
    {
        if (ffmpeg is null) return;
        var file = await Video(false);
        Assert.Empty(await ffmpeg.ReadRounds(file, null, default));
        var still = await ffmpeg.Still(file, 1, default);
        Assert.Equal([0xFF, 0xD8], still[..2]);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ffmpeg.ReadRounds(file, null, new CancellationToken(true)));
    }

    [Fact]
    public async Task Encoder_ends_with_the_picture_even_when_sound_is_endless()
    {
        if (ffmpeg is null) return;
        var args = RecordingArgs.Build(new(new(1, 1, "x", true), "m", true, false, Path.Combine(folder, "p.mp4")), (320, 180));
        int mic = args.IndexOf("dshow");
        args[mic] = "lavfi"; args[mic + 2] = "sine=frequency=400"; args.Insert(mic - 1, "-re");
        using var p = ffmpeg.Create(args);
        p.Start();
        _ = p.StandardError.ReadToEndAsync();
        await using (var pipe = p.StandardInput.BaseStream) for (int i = 0; i < 30; i++) await pipe.WriteAsync(new byte[320 * 180 * 4]);
        using var limit = new CancellationTokenSource(10000);
        await p.WaitForExitAsync(limit.Token);
        Assert.Equal(0, p.ExitCode);
    }
}
