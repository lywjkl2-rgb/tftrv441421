using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;
using TftReview.Core.Windows;

namespace TftReview.Core.Media;

public sealed record RecordingOptions(CaptureTarget Target, string? Microphone, bool Compatible, bool Trial, string File);
public sealed record RecordingResult(string File, TimeSpan Length, string Reason, bool Trial);

public static class RecordingArgs
{
    const string Fit = "scale=1280:720:force_original_aspect_ratio=decrease:force_divisible_by=2";

    public static List<string> Build(RecordingOptions o, (int Width, int Height) pipe)
    {
        var a = new List<string> { "-loglevel", "warning", "-nostats" };
        bool mic = o.Microphone is not null, direct = !o.Target.IsDesktop && !o.Compatible;
        void Mic() { if (mic) a.AddRange(["-f", "dshow", "-i", "audio=" + o.Microphone]); }

        if (direct)
        {
            Mic();
            a.AddRange(["-filter_complex", $"gfxcapture=hwnd={o.Target.Handle}:max_framerate=15:resize_mode=scale_aspect,hwdownload,format=bgra,setpts=PTS-STARTPTS,fps=15,{Fit}[v]", "-map", "[v]"]);
            if (mic) a.AddRange(["-map", "0:a:0"]);
        }
        else
        {
            if (o.Target.IsDesktop) a.AddRange(["-f", "gdigrab", "-framerate", "15", "-offset_x", "0", "-offset_y", "0", "-video_size", $"{pipe.Width}x{pipe.Height}", "-i", "desktop"]);
            else a.AddRange(["-f", "rawvideo", "-pixel_format", "bgra", "-video_size", $"{pipe.Width}x{pipe.Height}", "-framerate", "15", "-i", "pipe:0"]);
            Mic();
            a.AddRange(["-map", "0:v:0", "-vf", Fit]);
            if (mic) a.AddRange(["-map", "1:a:0"]);
        }
        // Without -shortest a live microphone keeps the encoder open after the window is gone.
        a.AddRange(mic ? ["-c:a", "aac", "-b:a", "128k", "-shortest"] : ["-an"]);
        if (o.Trial) a.AddRange(["-t", "10"]);
        a.AddRange(["-c:v", "libx264", "-preset", "ultrafast", "-threads", "3", "-pix_fmt", "yuv420p", "-crf", "23", "-maxrate", "4000k", "-bufsize", "8000k", "-g", "30",
            "-movflags", "+frag_keyframe+empty_moov", "-n", o.File]);
        return a;
    }

    /// <summary>Fragmented MP4 stays playable after a crash, so a long recording is kept even on a bad exit.</summary>
    public static bool Usable(int exit, long size, double seconds, bool trial) =>
        exit == 0 ? size >= 4096 : !trial && seconds >= 15 && size >= 102400;

    public static string Explain(string log)
    {
        var s = log.ToLowerInvariant();
        if (s.Contains("no space left")) return "저장 공간이 부족합니다.";
        if (s.Contains("permission denied") || s.Contains("error opening output")) return "저장 폴더에 쓸 수 없습니다.";
        if (s.Contains("audio=") || s.Contains("could not find audio") || s.Contains("could not run graph")) return "마이크를 열지 못했습니다. 다른 마이크나 '마이크 없음'으로 시도하세요.";
        if (s.Contains("d3d11") || s.Contains("gdigrab") || s.Contains("gfxcapture")) return "화면을 읽지 못했습니다. 게임 창을 다시 띄우거나 호환 모드를 켜 보세요.";
        return "녹화하지 못했습니다.";
    }
}

[SupportedOSPlatform("windows")]
public sealed class Recording
{
    readonly CancellationTokenSource stop = new();
    volatile string reason = "";

    public event Action<TimeSpan, long>? Progress;
    public void Stop() => stop.Cancel();

    /// <summary>Runs until stopped, the window closes, or the encoder ends. Throws when nothing usable was recorded.</summary>
    public async Task<RecordingResult> Run(Ffmpeg ffmpeg, RecordingOptions o, string errorFile)
    {
        var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(o.File))!);
        if (drive.AvailableFreeSpace < (o.Trial ? 150L : 2500L) << 20) throw new IOException($"저장 공간이 부족합니다. {(o.Trial ? "150MB" : "2.5GB")} 이상 비워 주세요.");
        if (!o.Target.IsDesktop && (!o.Target.IsAlive || o.Target.IsMinimized)) throw new InvalidOperationException("창을 복원한 뒤 목록을 새로고침하고 다시 선택하세요.");

        bool pipe = o.Compatible && !o.Target.IsDesktop;
        var size = o.Target.IsDesktop ? NativeWindows.PrimaryScreen() : pipe ? o.Target.ClientSize() : (0, 0);
        using var p = ffmpeg.Create(RecordingArgs.Build(o, size));
        var log = new StringBuilder();
        p.ErrorDataReceived += (_, e) => { if (e.Data is { } line) lock (log) { if (log.Length > 20000) log.Remove(0, 10000); log.AppendLine(line); } };
        p.Start();
        p.BeginErrorReadLine();
        var clock = Stopwatch.StartNew();
        using var pump = new CancellationTokenSource();
        var writer = pipe ? Task.Run(() =>
        {
            try { WindowPump.Run(o.Target, size, p, pump.Token); }
            catch (IOException) { }
            catch (Exception e) { lock (log) log.AppendLine(e.Message); }
        }) : Task.CompletedTask;

        var exit = p.WaitForExitAsync();
        bool asked = false;
        double askedAt = 0;
        long Size() => new FileInfo(o.File) is { Exists: true } f ? f.Length : 0;
        void Ask(string why)
        {
            if (asked) return;
            asked = true; askedAt = clock.Elapsed.TotalSeconds; reason = why;
            if (pipe) { pump.Cancel(); return; }
            try { p.StandardInput.WriteLine("q"); p.StandardInput.Flush(); } catch (Exception e) when (e is IOException or InvalidOperationException) { }
        }
        try
        {
            while (!exit.IsCompleted)
            {
                await Task.WhenAny(exit, Task.Delay(400));
                if (exit.IsCompleted) break;
                double t = clock.Elapsed.TotalSeconds;
                if (asked) { if (t > askedAt + 10) Ffmpeg.Kill(p); continue; }
                if (stop.IsCancellationRequested) Ask("");
                else if (o.Trial && t > 17) Ask("");
                else if (!o.Target.IsDesktop && !o.Target.IsAlive) Ask("게임 창이 닫혀 녹화를 마쳤습니다.");
                else if (t > 18 && Size() < 4096) { lock (log) log.AppendLine("Timeout: no output."); Ask("화면이나 마이크에서 신호가 오지 않았습니다."); }
                else if (drive.AvailableFreeSpace < 100L << 20) Ask("저장 공간이 부족해 녹화를 멈췄습니다.");
                else Progress?.Invoke(clock.Elapsed, Size());
            }
        }
        finally { pump.Cancel(); Ffmpeg.Kill(p); }
        p.WaitForExit();
        await Task.WhenAny(writer, Task.Delay(3000));

        var length = clock.Elapsed;
        if (!asked && !o.Trial)
            reason = !o.Target.IsDesktop && !o.Target.IsAlive ? "게임 창이 닫혀 녹화를 마쳤습니다."
                : !o.Target.IsDesktop && o.Target.IsMinimized ? "게임 창이 최소화되어 녹화가 끝났습니다."
                : "녹화가 예상보다 일찍 끝났습니다. 마이크 연결을 확인하세요.";
        bool usable = RecordingArgs.Usable(p.ExitCode, Size(), length.TotalSeconds, o.Trial);
        if (usable && p.ExitCode != 0) reason = (reason + " 비정상 종료되어 끝부분이 빠졌을 수 있습니다.").Trim();
        if (!usable || p.ExitCode != 0 || (!asked && !o.Trial))
        {
            string text; lock (log) text = log.ToString();
            await File.WriteAllTextAsync(errorFile, $"{DateTime.Now} · {(pipe ? "compatible" : o.Target.IsDesktop ? "desktop" : "window")} · {o.Microphone ?? "no mic"} · exit {p.ExitCode} · {reason}\n{text}");
            if (!usable) throw new InvalidOperationException(reason != "" && !text.Contains("rror") ? reason : RecordingArgs.Explain(text));
        }
        return new RecordingResult(o.File, length, reason, o.Trial);
    }
}
