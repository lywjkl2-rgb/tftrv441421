using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace TftReview.Core.Media;

public sealed record ReviewZip(string File, int Frames, bool Voice)
{
    public sealed record Options(int Interval, bool Voice, bool Notes);

    public static async Task<ReviewZip> Create(Ffmpeg ffmpeg, Match match, string output, Options options, IProgress<string>? report, CancellationToken stop)
    {
        Directory.CreateDirectory(output);
        string id = Guid.NewGuid().ToString("N"), work = Path.Combine(output, ".work-" + id), part = Path.Combine(output, id + ".part");
        Directory.CreateDirectory(work);
        try
        {
            var info = await ffmpeg.Probe(match.Video, stop);
            var times = new List<double>();
            var stamp = new Regex(@"pts_time:\s*([-+0-9.eE]+)");
            int gap = options.Interval;
            // '%' in the folder name would otherwise be read as a numbering pattern.
            var pattern = Path.Combine(work.Replace("%", "%%"), "frame-%04d.jpg");
            await ffmpeg.Run(["-loglevel", "info", "-threads", "3", "-i", match.Video, "-map", "0:v:0", "-an",
                "-vf", $"setpts=PTS-STARTPTS,select='isnan(prev_selected_t)+gt(floor(t/{gap}),floor(prev_selected_t/{gap}))',showinfo,scale='min(1280,iw)':-2",
                "-fps_mode", "vfr", "-map_metadata", "-1", "-q:v", "4", "-start_number", "1", pattern], stop, line =>
            {
                if (!line.Contains("Parsed_showinfo")) return;
                if (stamp.Match(line) is { Success: true } m && double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double t))
                {
                    times.Add(t);
                    if (times.Count % 5 == 1) report?.Report($"화면 추출 중 {(info.Seconds > 0 ? Math.Min(99, (int)(100 * t / info.Seconds)) : 0)}% · {times.Count}장");
                }
            });
            var frames = Directory.GetFiles(work, "frame-*.jpg").Order(StringComparer.Ordinal).ToArray();
            if (frames.Length == 0 || frames.Length != times.Count) throw new InvalidDataException("화면과 시간표가 일치하지 않습니다. 원본 재생을 확인하세요.");

            var csv = new StringBuilder("image,video_time,seconds,round\r\n");
            for (int i = 0; i < times.Count; i++)
                csv.Append(CultureInfo.InvariantCulture, $"{Path.GetFileName(frames[i])},{TimeSpan.FromSeconds(times[i]):hh\\:mm\\:ss},{times[i]:F1},{match.Rounds.LastOrDefault(r => r.Start <= times[i])?.Stage}\r\n");
            void Text(string name, string text) => System.IO.File.WriteAllText(Path.Combine(work, name), text, new UTF8Encoding(true));
            Text("timeline.csv", csv.ToString());
            Text("요청.md", AiExchange.RequestText);
            if (match.Rounds.Count > 0) Text("rounds.csv", AiExchange.RoundsCsv(match.Rounds));
            if (options.Notes) { Text("기록.txt", AiExchange.NotesText(match)); Text("결과.txt", AiExchange.ResultText(match)); }

            bool voice = options.Voice && info.HasAudio;
            if (voice)
            {
                report?.Report("음성 압축 중");
                await ffmpeg.Run(["-v", "error", "-i", match.Video, "-map", "0:a:0", "-vn", "-map_metadata", "-1", "-ac", "1", "-ar", "16000", "-c:a", "aac", "-b:a", "48k", Path.Combine(work, "voice.m4a")], stop);
            }
            report?.Report("ZIP 만드는 중");
            await Task.Run(() => ZipFile.CreateFromDirectory(work, part, CompressionLevel.Fastest, false), stop);
            stop.ThrowIfCancellationRequested();
            var final = Path.Combine(output, $"TFT-Review-{match.Played:yyyyMMdd-HHmm}-{id[..5]}.zip");
            System.IO.File.Move(part, final);
            return new ReviewZip(final, frames.Length, voice);
        }
        finally { System.IO.File.Delete(part); Directory.Delete(work, true); }
    }
}
