using System.Text.Json;
using TftReview.Core;
using TftReview.Core.Media;
using TftReview.Core.Online;
using TftReview.Core.Windows;

namespace TftReview.Tests;

public sealed class DataTests : IDisposable
{
    readonly string folder = Directory.CreateTempSubdirectory("tft").FullName;
    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void Imports_old_notes_without_touching_them()
    {
        var old = """[{"Name":"리롤","Date":"2026-12-28","Mode":"느린 리롤","Video":"a.mp4","Audio":"","Goal":"g","Notes":"n","Rank":3,"Scenes":[{"Stage":"3-2","Time":"12:05","State":"43G","Choice":"hold","Alternative":"roll","Tag":"경제 실수"}]}]""";
        File.WriteAllText(Path.Combine(folder, "games.json"), old);
        var lib = Library.Open(folder);
        var m = Assert.Single(lib.Matches);
        Assert.Equal(("리롤", 3, "경제", "43G"), (m.Deck, m.Rank, m.Scenes[0].Mistake, m.Scenes[0].State));
        lib.Save();
        Assert.Equal(old, File.ReadAllText(Path.Combine(folder, "games.json")));
        Assert.Single(Library.Open(folder).Matches);
    }

    [Fact]
    public void Damaged_file_falls_back_to_backup_and_is_kept()
    {
        var lib = Library.Open(folder);
        lib.Matches.Add(new Match { Deck = "A" }); lib.Save();
        lib.Matches.Add(new Match { Deck = "B" }); lib.Save();
        File.WriteAllText(lib.FilePath, new string('\0', 64));
        lib = Library.Open(folder);
        Assert.Equal("A", Assert.Single(lib.Matches).Deck);
        Assert.NotEqual("", lib.Notice);
        lib.Save();
        Assert.Single(Directory.GetFiles(folder, "library-broken-*"));
        Assert.Single(JsonSerializer.Deserialize<List<Match>>(File.ReadAllText(lib.FilePath + ".bak"))!);
        Assert.Equal("", Library.Open(folder).Notice);
    }

    [Fact]
    public void Statistics_ignore_matches_without_a_rank()
    {
        var s = new Stats([new() { Rank = 1, Deck = "x" }, new() { Rank = 7, Deck = "x", Scenes = [new() { Mistake = "경제" }, new() { Mistake = "경제" }, new() { Mistake = "배치" }] }, new()]);
        Assert.Equal((3, 2, 4.0, 50.0), (s.Total, s.Ranked, s.Average, s.TopFour));
        Assert.Equal(("경제", 2), (s.Mistakes[0].Name, s.Mistakes[0].Value));
        Assert.Null(new Stats([]).Average);
    }

    [Fact]
    public void Reads_an_answer_and_replaces_only_ai_scenes()
    {
        var m = new Match { Scenes = [new() { Stage = "2-1", State = "mine" }, new() { Stage = "2-2", State = "old", FromAi = true }] };
        var a = AiExchange.Read("""
            총평입니다. {중괄호}도 있습니다.

            ```json
            {"tft_review": 1, "goal": "레벨업", "scenes": [{"stage":"3-2","time":"11:00","state":"93골드","choice":"멈춤 { }","alternative":"8골드 더","mistake":"레벨업 타이밍"},{"stage":"4-3","state":"리롤","mistake":""}]}
            ```
            """);
        AiExchange.Apply(m, a);
        Assert.Equal(["mine", "93골드", "리롤"], m.Scenes.Select(s => s.State));
        Assert.Equal(["", "레벨업", ""], m.Scenes.Select(s => s.Mistake));
        Assert.Equal(("레벨업", "총평입니다. {중괄호}도 있습니다."), (m.Goal, m.Reviews[0].Text));
    }

    [Theory]
    [InlineData("그냥 글")]
    [InlineData("\"tft_review\" 깨진 {\"tft_review\": 1, ")]
    [InlineData("```json\n{\"tft_review\": 1, \"scenes\": [}\n```")]
    public void Keeps_plain_or_broken_answers_as_text(string text)
    {
        var a = AiExchange.Read(text);
        Assert.Equal(text.Trim(), a.Text);
        Assert.Empty(a.Scenes);
    }

    [Fact]
    public void Exported_notes_hide_the_result()
    {
        var m = new Match { Deck = "클래식", Rank = 5, Notes = "후회", Scenes = [new() { State = "a" }] };
        Assert.DoesNotContain("5위", AiExchange.NotesText(m));
        Assert.DoesNotContain("후회", AiExchange.NotesText(m));
        Assert.Contains("5위", AiExchange.ResultText(m));
        Assert.DoesNotContain("%MISTAKES%", AiExchange.RequestText);
    }

    [Theory]
    [InlineData(0, 5000, 3, true, true)]
    [InlineData(0, 100, 3, true, false)]
    [InlineData(-1, 900000, 600, false, true)]
    [InlineData(-1, 900000, 600, true, false)]
    [InlineData(-1, 900000, 5, false, false)]
    public void Decides_which_recordings_to_keep(int exit, long size, double seconds, bool trial, bool keep) =>
        Assert.Equal(keep, RecordingArgs.Usable(exit, size, seconds, trial));

    [Fact]
    public void Never_falls_back_to_the_whole_screen()
    {
        var window = new CaptureTarget(12345, 1, "게임", true);
        foreach (var compatible in new[] { true, false })
        {
            var args = RecordingArgs.Build(new(window, "Mic", compatible, false, "a.mp4"), (640, 360));
            Assert.DoesNotContain("desktop", args);
            Assert.Contains("-shortest", args);
        }
        Assert.DoesNotContain("-shortest", RecordingArgs.Build(new(window, null, true, false, "a.mp4"), (640, 360)));
    }

    [Fact]
    public void Lists_real_microphones_first() =>
        Assert.Equal(["마이크 배열", "CABLE Output"], Microphones.Parse("[x] \"CABLE Output\" (audio)\n[x] \"Camera\" (video)\n[x]   Alternative name \"@device\"\n[x] \"마이크 배열\" (audio)\n"));

    [Fact]
    public void Update_state_can_go_forward_and_back()
    {
        var paths = new AppPaths(folder);
        var u = new Updater(new HttpClient(), paths, new Version(2, 0, 0));
        Assert.Null(u.Previous);
        u.Activate(new Version(1, 2, 5)); File.WriteAllText(paths.Versioned(new Version(1, 2, 5)), "");
        u.Activate(new Version(2, 0, 0));
        Assert.Equal((new Version(2, 0, 0), new Version(1, 2, 5)), (u.Active, u.Previous));
        Assert.Equal(new Version(1, 2, 5), Updater.Parse("\uFEFF{\"version\":\"1.2.5\",\"sha256\":\"ab\"}").Version);
    }

    [Fact]
    public async Task Finds_the_matching_riot_game()
    {
        var played = new DateTime(2026, 12, 28, 20, 2, 0);
        long end = new DateTimeOffset(played.AddMinutes(32)).ToUnixTimeMilliseconds();
        var http = new HttpClient(new Fake(path => path switch
        {
            var p when p.Contains("/accounts/") => """{"puuid":"me"}""",
            var p when p.EndsWith("ids?count=20") => """["KR_2","KR_1"]""",
            var p when p.EndsWith("KR_2") => $$$"""{"info":{"game_datetime":{{{end + 7200000}}},"game_length":1900.5}}""",
            _ => $$$"""{"info":{"game_datetime":{{{end}}},"game_length":1900.5,"game_version":"Version 16.1.1 (x)","tft_set_number":99,"participants":[{"puuid":"other"},{"puuid":"me","placement":4,"level":9,"gold_left":2,"units":[{"character_id":"TFT99_Yuumi","tier":2,"itemNames":["TFT_Item_JeweledGauntlet"]}],"traits":[{"name":"TFT99_Classic","num_units":6,"tier_current":3},{"name":"TFT99_Off","num_units":1,"tier_current":0}]}]}}""",
        }));
        var r = await new Riot(http, "key").Find("이름#KR1", played, default);
        Assert.Equal(("KR_1", 4, "16.1"), (r!.MatchId, r.Placement, r.Patch));
        Assert.Equal("Yuumi 2성 (JeweledGauntlet)", Assert.Single(r.Units));
        Assert.Equal("Classic 6", Assert.Single(r.Traits));
    }

    sealed class Fake(Func<string, string> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) =>
            Task.FromResult(new HttpResponseMessage { Content = new StringContent(answer(r.RequestUri!.PathAndQuery)) });
    }
}
