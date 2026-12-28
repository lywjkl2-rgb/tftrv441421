using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using TftReview.App.ViewModels;
using TftReview.App.Views;
using TftReview.Core;
using TftReview.Core.Media;

namespace TftReview.UiTests;

public static class Host
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App.App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>Opens the real window without a display. Set SHOTS to a folder to keep pictures of every page.</summary>
public sealed class ScreenTests : IDisposable
{
    static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(Host));
    readonly string root = Directory.CreateTempSubdirectory("tft-ui").FullName;
    public void Dispose() => Directory.Delete(root, true);

    static void Settle() { for (int i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); } }
    static void Shot(Window w, string name) { Settle(); if (Environment.GetEnvironmentVariable("SHOTS") is { Length: > 0 } to) w.CaptureRenderedFrame()?.Save(Path.Combine(to, name + ".png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions()); }

    static Round R(string stage, double start, int level, int xp, int gold, int goldEnd, int hp, int hpEnd, bool? won) => new()
    { Stage = stage, Start = start, End = start + 48, Level = level, LevelEnd = level, XpStart = xp, XpEnd = xp, Gold = gold, GoldEnd = goldEnd, Spent = Math.Max(0, gold - goldEnd), Health = hp, HealthEnd = hpEnd, Won = won };

    static Match Sample(string video) => new()
    {
        Deck = "사이버 도시 연패 운영", Rank = 3, Played = new DateTime(2026, 12, 28, 20, 51, 0), Goal = "3-2에 7레벨까지 필요한 골드를 먼저 계산한다", Video = video,
        Rounds = [R("2-1", 200, 3, 67, 12, 14, 100, 94, false), R("3-1", 520, 5, 20, 82, 93, 83, 83, true), R("3-2", 570, 6, 78, 93, 8, 83, 72, false), R("3-3", 620, 6, 78, 22, 31, 72, 63, false), R("3-5", 720, 6, 83, 55, 55, 63, 41, false), R("4-1", 830, 7, 10, 58, 30, 41, 41, true)],
        Scenes = [new() { Stage = "3-2", Time = "09:30", State = "93골드, 5레벨, 체력 83. 연승 중이었다.", Choice = "6레벨에서 멈추고 리롤을 눌렀다.", Alternative = "상점을 두 번 덜 넘기고 7레벨을 먼저 찍는다.", Mistake = "레벨업", FromAi = true }],
        Reviews = [new() { Text = "3스테이지에서 체력을 가장 많이 잃었습니다.\n7레벨이 늦어진 것이 시작입니다." }],
    };

    MainViewModel Open(params Match[] matches)
    {
        var paths = new AppPaths(root);
        var lib = Library.Open(paths.Notes); lib.Matches.AddRange(matches); lib.Save();
        return new MainViewModel(paths, live: true, Environment.GetEnvironmentVariable("TEST_ENGINE") is { Length: > 0 } e ? new Ffmpeg(e) : null);
    }

    [Fact]
    public Task Every_page_opens_with_and_without_data() => Session.Dispatch(async () =>
    {
        var empty = new MainWindow { DataContext = Open() }; empty.Show(); Shot(empty, "empty"); empty.Close();

        var video = Environment.GetEnvironmentVariable("TEST_VIDEO") ?? "";
        var vm = Open(Sample(video), new() { Deck = "난동꾼 리롤", Rank = 6, Played = new(2026, 12, 27), Scenes = [new() { Mistake = "경제" }, new() { Mistake = "경제" }, new() { Mistake = "배치" }] }, new() { Deck = "난동꾼 리롤", Rank = 2, Played = new(2026, 12, 26) }, new() { Played = new(2026, 12, 25) });
        var w = new MainWindow { DataContext = vm }; w.Show(); Settle();
        var m = vm.Selected!;
        m.SelectedRound = m.Rounds[2];
        if (video != "") await Task.Delay(1500);
        Shot(w, "timeline");
        for (int i = 1; i < 4; i++) { m.Tab = i; Shot(w, "tab" + i); }
        foreach (var page in new[] { "stats", "training", "record", "settings" }) { vm.Page = page; if (page == "training") vm.RevealCommand.Execute(null); Shot(w, page); }
        vm.Page = "match"; m.Tab = 0; vm.DeleteMatchCommand.Execute(null); Shot(w, "delete");
        Assert.Equal(4, vm.Matches.Count);
        w.Width = 1080; w.Height = 600; vm.CancelDeleteCommand.Execute(null); Shot(w, "small");
        w.Close();
        return true; // A result is required: without one the session would not wait for the awaits above.
    }, default);

    [Fact]
    public Task Edits_are_saved_when_the_window_closes() => Session.Dispatch(() =>
    {
        var vm = Open(); var w = new MainWindow { DataContext = vm }; w.Show();
        vm.NewMatchCommand.Execute(null); Settle();
        var m = vm.Selected!;
        Assert.Null(m.Match.Rank);
        m.Deck = "테스트 덱"; m.RankIndex = 4;
        m.Match.Rounds = [R("3-5", 720, 6, 83, 55, 55, 63, 41, false)]; m.Refresh();
        m.SelectedRound = m.Rounds[0]; m.SceneFromRoundCommand.Execute(null); Settle();
        m.Answer = """
            좋았습니다.
            ```json
            {"tft_review":1,"goal":"이자 먼저","scenes":[{"stage":"4-1","time":"13:50","state":"30골드","choice":"리롤","alternative":"레벨업","mistake":"레벨업"}]}
            ```
            """;
        m.ImportAnswerCommand.Execute(null); Settle();
        w.Close(); Settle();

        var saved = Assert.Single(Library.Open(new AppPaths(root).Notes).Matches);
        Assert.Equal(("테스트 덱", 4, "이자 먼저"), (saved.Deck, saved.Rank, saved.Goal));
        Assert.Equal(["3-5", "4-1"], saved.Scenes.Select(s => s.Stage));
        Assert.Contains("55골드", saved.Scenes[0].State);
        Assert.Single(saved.Reviews);
    }, default);

    [Fact]
    public Task Delete_needs_a_second_click() => Session.Dispatch(() =>
    {
        var vm = Open(Sample(""), new Match { Deck = "남는 경기", Played = new(2026, 1, 1) });
        vm.DeleteMatchCommand.Execute(null); Assert.Equal(2, vm.Matches.Count);
        vm.Selected = vm.Matches[1]; Assert.False(vm.ConfirmDelete);
        vm.Selected = vm.Matches[0]; vm.DeleteMatchCommand.Execute(null); vm.DeleteMatchCommand.Execute(null);
        Assert.Equal("남는 경기", Assert.Single(vm.Matches).Deck);
    }, default);

    [Fact]
    public Task A_recording_saved_in_the_background_leaves_the_page_alone() => Session.Dispatch(async () =>
    {
        var vm = Open(Sample("")); var w = new MainWindow { DataContext = vm }; w.Show(); Settle();
        vm.Page = "record"; Settle();
        await vm.AddRecording(Path.Combine(root, "missing.mp4"), DateTime.Now, show: false); Settle();
        Assert.Equal(("record", 2), (vm.Page, vm.Matches.Count));
        w.Close();
        return true;
    }, default);
}
