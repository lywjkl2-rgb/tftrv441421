using System.Diagnostics;
using System.Text.Json;
using TftReview.Core.Media;

namespace TftReview.Core.Online;

/// <summary>Uses the release layout and folder contract of 1.x, so old installations update straight into this version.</summary>
public sealed class Updater(HttpClient http, AppPaths paths, Version current)
{
    const string Host = "https://github.com/lywjkl2-rgb/tftrv441421/releases/";
    public sealed record Release(Version Version, string Hash);

    public static Release Parse(string json)
    {
        using var d = JsonDocument.Parse(json.TrimStart('\uFEFF'));
        return new Release(Version.Parse(d.RootElement.GetProperty("version").GetString()!), d.RootElement.GetProperty("sha256").GetString()!);
    }

    public Version Active => File.Exists(paths.ActiveFile) && Version.TryParse(File.ReadAllText(paths.ActiveFile), out var v) ? v : current;
    public Version? Previous => File.Exists(paths.ActiveFile + ".bak") && Version.TryParse(File.ReadAllText(paths.ActiveFile + ".bak"), out var v) && File.Exists(paths.Versioned(v)) ? v : null;

    public void Activate(Version v)
    {
        var temp = paths.ActiveFile + ".new";
        File.WriteAllText(temp, v.ToString());
        if (File.Exists(paths.ActiveFile)) File.Replace(temp, paths.ActiveFile, paths.ActiveFile + ".bak"); else File.Move(temp, paths.ActiveFile);
    }

    public async Task<Release?> Check(CancellationToken stop)
    {
        var r = Parse(await http.GetStringAsync(Host + "latest/download/desktop.json", stop));
        return r.Version > current ? r : null;
    }

    public async Task Install(Release release, IProgress<string> report, CancellationToken stop)
    {
        var temp = Path.Combine(paths.Root, Guid.NewGuid() + ".exe");
        try
        {
            await Downloads.Save(http, $"{Host}download/v{release.Version}/TFTReviewLab-Setup.exe", temp, p => report.Report($"업데이트 내려받는 중 {p}%"), stop);
            if (await Task.Run(() => Ffmpeg.Hash(temp), stop) != release.Hash) throw new InvalidDataException("업데이트 파일 검증에 실패했습니다.");
            await CheckStarts(temp, stop);
            File.Move(temp, paths.Versioned(release.Version), true);
            Activate(release.Version);
        }
        finally { File.Delete(temp); }
    }

    public async Task Restore(CancellationToken stop)
    {
        var v = Previous ?? throw new InvalidOperationException("되돌릴 이전 버전이 없습니다.");
        await CheckStarts(paths.Versioned(v), stop);
        Activate(v);
    }

    static async Task CheckStarts(string exe, CancellationToken stop)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, "--health") { UseShellExecute = false })!;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(30000);
        try { await p.WaitForExitAsync(limit.Token); } catch (OperationCanceledException) { Ffmpeg.Kill(p); }
        if (!p.HasExited || p.ExitCode != 0) throw new InvalidOperationException("새 버전이 정상적으로 시작되지 않아 적용하지 않았습니다.");
    }
}
