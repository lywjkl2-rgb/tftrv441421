using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using TftReview.Core.Hud;

namespace TftReview.Core.Media;

public sealed partial class Ffmpeg(string path)
{
    public const string Package = "https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip";
    public const string ZipHash = "b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd";
    public const string BinHash = "ed8f66cb877087a96f5bbb40a2944f0e764f2ad8870d5cb647360d912e62bc07";

    public string Path => path;
    public bool Installed => File.Exists(path);

    public static Ffmpeg In(string root) => new(System.IO.Path.Combine(root, $"ffmpeg-{BinHash[..10]}.exe"));

    public static string Hash(string file)
    {
        using var s = File.OpenRead(file);
        return Convert.ToHexStringLower(SHA256.HashData(s));
    }

    public async Task Install(HttpClient http, IProgress<string> report, CancellationToken stop)
    {
        var folder = System.IO.Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(folder);
        string zip = System.IO.Path.Combine(folder, Guid.NewGuid() + ".zip"), temp = zip + ".tmp";
        try
        {
            await Downloads.Save(http, Package, zip, p => report.Report($"녹화 엔진 내려받는 중 {p}%"), stop);
            report.Report("녹화 엔진 확인 중");
            await Task.Run(() =>
            {
                if (Hash(zip) != ZipHash) throw new InvalidDataException("녹화 엔진 다운로드 검증에 실패했습니다.");
                using (var a = ZipFile.OpenRead(zip)) a.Entries.Single(e => e.FullName.EndsWith("/bin/ffmpeg.exe", StringComparison.OrdinalIgnoreCase)).ExtractToFile(temp);
                if (Hash(temp) != BinHash) throw new InvalidDataException("녹화 엔진 파일 검증에 실패했습니다.");
                File.Move(temp, path, true);
            }, stop);
        }
        finally { File.Delete(zip); File.Delete(temp); }
    }

    public Process Create(IEnumerable<string> args, bool pipeOut = false)
    {
        var info = new ProcessStartInfo(path)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardInput = true,
            RedirectStandardOutput = pipeOut, StandardErrorEncoding = Encoding.UTF8,
        };
        info.ArgumentList.Add("-hide_banner");
        foreach (var a in args) info.ArgumentList.Add(a);
        return new Process { StartInfo = info };
    }

    /// <summary>Runs to completion and returns the log. Cancelling ends the process.</summary>
    public async Task<string> Run(IEnumerable<string> args, CancellationToken stop, Action<string>? line = null, bool check = true)
    {
        using var p = Create(args.Prepend("-nostdin"));
        p.Start();
        using var _ = stop.Register(() => Kill(p));
        var log = new StringBuilder();
        while (await p.StandardError.ReadLineAsync(CancellationToken.None) is { } row)
        {
            if (log.Length > 40000) log.Remove(0, 20000);
            log.AppendLine(row); line?.Invoke(row);
        }
        await p.WaitForExitAsync(CancellationToken.None);
        stop.ThrowIfCancellationRequested();
        if (check && p.ExitCode != 0) throw new InvalidOperationException("영상 처리 실패 · " + Tail(log.ToString()));
        return log.ToString();
    }

    public static void Kill(Process p) { try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } }
    public static string Tail(string log) => log.Trim() is var t && t.Length > 400 ? t[^400..] : t;

    public sealed record MediaInfo(int Width, int Height, double Seconds, bool HasAudio);

    public async Task<MediaInfo> Probe(string file, CancellationToken stop)
    {
        var log = await Run(["-i", file], stop, check: false);
        var size = VideoSize().Match(log);
        if (!size.Success) throw new InvalidDataException("영상 파일을 읽을 수 없습니다.");
        var d = DurationText().Match(log);
        double seconds = d.Success ? TimeSpan.Parse(d.Groups[1].Value, CultureInfo.InvariantCulture).TotalSeconds : 0;
        return new MediaInfo(int.Parse(size.Groups[1].Value), int.Parse(size.Groups[2].Value), seconds, AudioStream().IsMatch(log));
    }

    [GeneratedRegex(@"Stream #0:.*Video:.*?\b(\d{2,5})x(\d{2,5})\b")] private static partial Regex VideoSize();
    [GeneratedRegex(@"Stream #0:.*Audio:")] private static partial Regex AudioStream();
    [GeneratedRegex(@"Duration: (\d+:\d\d:\d\d\.\d+)")] private static partial Regex DurationText();

    /// <summary>Reads one frame per second and turns the interface numbers into rounds.</summary>
    public async Task<List<Round>> ReadRounds(string file, IProgress<string>? report, CancellationToken stop)
    {
        var info = await Probe(file, stop);
        int width = (int)(info.Width * 720.0 / info.Height / 2) * 2;
        using var p = Create(["-nostdin", "-v", "error", "-threads", "3", "-i", file, "-an", "-vf", $"fps=1:start_time=0,scale={width}:720:flags=bicubic,format=rgb24", "-f", "rawvideo", "pipe:1"], pipeOut: true);
        p.Start();
        using var _ = stop.Register(() => Kill(p));
        var errors = p.StandardError.ReadToEndAsync(CancellationToken.None);
        var reader = new HudReader(GlyphBook.Default);
        var samples = new List<Sample>();
        var pixels = new byte[width * 720 * 3];
        var output = p.StandardOutput.BaseStream;
        await Task.Run(() =>
        {
            for (int t = 0; output.ReadAtLeast(pixels, pixels.Length, false) == pixels.Length; t++)
            {
                stop.ThrowIfCancellationRequested();
                samples.Add(new Sample(t, reader.Read(new RgbFrame(width, 720, pixels))));
                if (t % 20 == 0) report?.Report($"화면 숫자 읽는 중 {(info.Seconds > 0 ? Math.Min(99, (int)(100 * t / info.Seconds)) : 0)}%");
            }
        }, CancellationToken.None);
        await p.WaitForExitAsync(CancellationToken.None);
        stop.ThrowIfCancellationRequested();
        if (p.ExitCode != 0) throw new InvalidOperationException("영상 처리 실패 · " + Tail(await errors));
        return Timeline.Build(samples);
    }

    /// <summary>Extracts a single picture for the timeline preview.</summary>
    public async Task<byte[]> Still(string file, double seconds, CancellationToken stop)
    {
        using var p = Create(["-nostdin", "-v", "error", "-ss", seconds.ToString("F2", CultureInfo.InvariantCulture), "-i", file, "-frames:v", "1", "-c:v", "mjpeg", "-q:v", "3", "-f", "image2pipe", "pipe:1"], pipeOut: true);
        p.Start();
        using var _ = stop.Register(() => Kill(p));
        var errors = p.StandardError.ReadToEndAsync(CancellationToken.None);
        using var data = new MemoryStream();
        await p.StandardOutput.BaseStream.CopyToAsync(data, CancellationToken.None);
        await p.WaitForExitAsync(CancellationToken.None);
        await errors;
        stop.ThrowIfCancellationRequested();
        return data.ToArray();
    }
}

public static class Downloads
{
    public static async Task Save(HttpClient http, string url, string file, Action<int>? percent, CancellationToken stop)
    {
        using var r = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop);
        r.EnsureSuccessStatusCode();
        long total = r.Content.Headers.ContentLength ?? 0, done = 0;
        await using var from = await r.Content.ReadAsStreamAsync(stop);
        await using var to = File.Create(file);
        var buffer = new byte[1 << 17];
        int last = -1;
        for (int n; (n = await from.ReadAsync(buffer, stop)) > 0;)
        {
            await to.WriteAsync(buffer.AsMemory(0, n), stop);
            done += n;
            if (total > 0 && (int)(100 * done / total) is var p && p != last) percent?.Invoke(last = p);
        }
    }
}
