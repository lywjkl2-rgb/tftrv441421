using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TftReview.Core;
using TftReview.Core.Media;

namespace TftReview.App.ViewModels;

public sealed partial class SceneViewModel(Scene scene, Action changed) : ObservableObject
{
    public Scene Scene => scene;
    public static IReadOnlyList<string> MistakeChoices { get; } = ["", .. Mistakes.All];
    public bool FromAi => scene.FromAi;
    void Set(string value, string old, Action<string> put) { if (value == old) return; put(value ?? ""); changed(); }
    public string Stage { get => scene.Stage; set => Set(value, scene.Stage, v => scene.Stage = v); }
    public string Time { get => scene.Time; set => Set(value, scene.Time, v => scene.Time = v); }
    public string State { get => scene.State; set => Set(value, scene.State, v => scene.State = v); }
    public string Choice { get => scene.Choice; set => Set(value, scene.Choice, v => scene.Choice = v); }
    public string Alternative { get => scene.Alternative; set => Set(value, scene.Alternative, v => scene.Alternative = v); }
    public string Mistake { get => scene.Mistake; set => Set(value, scene.Mistake, v => scene.Mistake = v); }
}

public sealed class RoundViewModel(Round r, IEnumerable<Hint> hints)
{
    public Round Round => r;
    public string Stage => r.Stage;
    public string Time => Timeline.Clock(r.Start);
    public string Result => r.Won switch { true => "승", false => "패", _ => "–" };
    public bool Won => r.Won == true;
    public bool Lost => r.Won == false;
    static string Range(int? a, int? b) => a is null && b is null ? "–" : a == b || a is null || b is null ? $"{a ?? b}" : $"{a} → {b}";
    public string Level => Range(r.Level, r.LevelEnd) + (r.XpEnd is { } x && r.LevelEnd < 10 ? $"  ({x}%)" : "");
    public string Gold => Range(r.Gold, r.GoldEnd);
    public string Spent => r.Spent > 0 ? $"−{r.Spent}" : "";
    public string Health => r.Health is null ? "–" : r.HealthLost > 0 ? $"{r.Health} → {r.HealthEnd}" : $"{r.Health}";
    public string Hint { get; } = string.Join("\n", hints.Select(h => h.Text));
    public bool HasHint => Hint != "";
}

public sealed partial class MatchViewModel : ObservableObject
{
    readonly MainViewModel main;
    readonly Action changed;
    CancellationTokenSource? preview;

    public Match Match { get; }
    public ObservableCollection<SceneViewModel> Scenes { get; } = [];
    public ObservableCollection<RoundViewModel> Rounds { get; } = [];
    public ObservableCollection<AiReview> Reviews { get; } = [];
    public static IReadOnlyList<string> RankChoices { get; } = ["미입력", .. Enumerable.Range(1, 8).Select(i => i + "위")];
    public static IReadOnlyList<string> Intervals { get; } = ["5초마다 · 자세히", "10초마다 · 기본", "20초마다 · 간단히"];

    [ObservableProperty] RoundViewModel? selectedRound;
    [ObservableProperty] Bitmap? picture;
    [ObservableProperty] double position;
    [ObservableProperty] string answer = "";
    [ObservableProperty] int interval = 1;
    [ObservableProperty] bool includeVoice;
    [ObservableProperty] bool includeNotes = true;
    [ObservableProperty] int tab;

    public MatchViewModel(Match match, MainViewModel main)
    {
        Match = match; this.main = main;
        changed = () => { main.Changed(this); OnPropertyChanged(nameof(Title)); OnPropertyChanged(nameof(Subtitle)); };
        Refresh();
    }

    public string Title => Deck.Trim() == "" ? "이름 없는 경기" : Deck.Trim();
    public string Subtitle => $"{Match.Played:M월 d일 HH:mm}" + (Match.Rank is null ? " · 등수 미입력" : "");
    public string RankText => Match.Rank is { } r ? r + "위" : "–";
    public bool IsTopFour => Match.Rank is <= 4;
    public bool HasVideo => File.Exists(Match.Video);
    public bool HasRounds => Rounds.Count > 0;
    public bool NoRounds => !HasRounds;
    public bool HasScenes => Scenes.Count > 0;
    public bool NoScenes => !HasScenes;
    public string VideoText => Match.Video == "" ? "연결된 영상 없음" : HasVideo ? Path.GetFileName(Match.Video) : "영상 파일을 찾을 수 없음: " + Path.GetFileName(Match.Video);
    public string AudioText => Match.Audio == "" ? "" : "음성: " + Path.GetFileName(Match.Audio);
    public string PositionText => Timeline.Clock(Position);
    public string RiotText => Match.Riot is { } r ? $"{r.Placement}위 · {r.Level}레벨 · 패치 {r.Patch}\n{string.Join(", ", r.Units)}\n{string.Join(", ", r.Traits)}" : "";
    public bool HasRiot => Match.Riot is not null;

    public string Deck { get => Match.Deck; set { if (Match.Deck == value) return; Match.Deck = value ?? ""; OnPropertyChanged(); changed(); } }
    public string Style { get => Match.Style; set { if (Match.Style == value) return; Match.Style = value ?? ""; changed(); } }
    public string Goal { get => Match.Goal; set { if (Match.Goal == value) return; Match.Goal = value ?? ""; OnPropertyChanged(); changed(); } }
    public string Notes { get => Match.Notes; set { if (Match.Notes == value) return; Match.Notes = value ?? ""; changed(); } }
    public DateTime? Date { get => Match.Played.Date; set { if (value is not { } d || d == Match.Played.Date) return; Match.Played = d + Match.Played.TimeOfDay; changed(); } }
    public int RankIndex
    {
        get => Match.Rank ?? 0;
        set { int? rank = value is >= 1 and <= 8 ? value : null; if (rank == Match.Rank) return; Match.Rank = rank; OnPropertyChanged(); OnPropertyChanged(nameof(RankText)); OnPropertyChanged(nameof(IsTopFour)); changed(); }
    }

    public void Refresh()
    {
        Scenes.Clear(); foreach (var s in Match.Scenes) Scenes.Add(new SceneViewModel(s, changed));
        Reviews.Clear(); foreach (var r in Match.Reviews) Reviews.Add(r);
        var hints = Hints.Find(Match.Rounds);
        Rounds.Clear(); foreach (var r in Match.Rounds) Rounds.Add(new RoundViewModel(r, hints.Where(h => h.Round == r)));
        foreach (var n in new[] { nameof(HasRounds), nameof(NoRounds), nameof(HasScenes), nameof(NoScenes), nameof(HasVideo), nameof(VideoText), nameof(AudioText), nameof(Goal), nameof(RiotText), nameof(HasRiot), nameof(RankIndex), nameof(RankText), nameof(IsTopFour), nameof(Title), nameof(Subtitle) }) OnPropertyChanged(n);
    }

    partial void OnSelectedRoundChanged(RoundViewModel? value) { if (value is not null) Position = Math.Min(value.Round.Start + 3, value.Round.End); }
    partial void OnPositionChanged(double value) { OnPropertyChanged(nameof(PositionText)); _ = LoadPicture(); }

    async Task LoadPicture()
    {
        preview?.Cancel();
        if (!HasVideo || !main.Ffmpeg.Installed) return;
        var mine = preview = new CancellationTokenSource();
        try
        {
            await Task.Delay(120, mine.Token);
            var data = await main.Ffmpeg.Still(Match.Video, Position, mine.Token);
            if (!mine.IsCancellationRequested && data.Length > 0) Picture = new Bitmap(new MemoryStream(data));
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { main.Status = "화면을 불러오지 못했습니다. " + e.Message; }
    }

    [RelayCommand] void Seek(string seconds) => Position = Math.Max(0, Position + double.Parse(seconds));

    [RelayCommand]
    void AddScene()
    {
        Match.Scenes.Add(new Scene());
        Refresh(); changed(); Tab = 1;
    }

    /// <summary>Starts a note from the round on screen with everything the recording already tells us.</summary>
    [RelayCommand]
    void SceneFromRound()
    {
        var round = Match.Rounds.LastOrDefault(r => r.Start <= Position);
        var facts = round is null ? "" : string.Join(", ", new[] { round.Level is { } l ? $"{l}레벨" : null, round.Gold is { } g ? $"{g}골드" : null, round.Health is { } h ? $"체력 {h}" : null }.Where(x => x is not null));
        Match.Scenes.Add(new Scene { Stage = round?.Stage ?? "", Time = PositionText, State = facts, Mistake = round is null ? "" : Hints.Find(Match.Rounds).FirstOrDefault(x => x.Round == round)?.Mistake ?? "" });
        Refresh(); changed(); Tab = 1;
    }

    [RelayCommand] void RemoveScene(SceneViewModel s) { Match.Scenes.Remove(s.Scene); Refresh(); changed(); }

    [RelayCommand]
    async Task ReadVideo()
    {
        if (!HasVideo) { main.Status = "먼저 영상을 연결하세요."; return; }
        await main.Work(async (report, stop) =>
        {
            var rounds = await main.Ffmpeg.ReadRounds(Match.Video, report, stop);
            if (rounds.Count == 0) { main.Status = "영상에서 게임 화면을 찾지 못했습니다."; return; }
            Match.Rounds = rounds;
            Refresh(); changed();
            SelectedRound = Rounds.FirstOrDefault(r => r.HasHint) ?? Rounds[0];
            main.Status = $"{rounds.Count}개 라운드를 읽었습니다. 살펴볼 장면 {Rounds.Count(r => r.HasHint)}개를 표시했습니다.";
        });
    }

    [RelayCommand]
    async Task Export()
    {
        if (!HasVideo) { main.Status = "먼저 영상을 연결하세요."; return; }
        await main.Work(async (report, stop) =>
        {
            var zip = await ReviewZip.Create(main.Ffmpeg, Match, AppPaths.Exports, new(Interval switch { 0 => 5, 2 => 20, _ => 10 }, IncludeVoice, IncludeNotes), report, stop);
            main.Status = $"ZIP을 만들었습니다. 화면 {zip.Frames}장, {new FileInfo(zip.File).Length / 1048576.0:0.0}MB";
            MainViewModel.Reveal(zip.File);
        });
    }

    [RelayCommand]
    void ImportAnswer()
    {
        if (Answer.Trim() == "") { main.Status = "AI 답변을 먼저 붙여 넣으세요."; return; }
        var a = AiExchange.Read(Answer);
        AiExchange.Apply(Match, a);
        Answer = ""; Refresh(); changed();
        main.Status = a.Scenes.Count > 0 ? $"분석을 저장하고 장면 {a.Scenes.Count}개를 추가했습니다." : "분석을 글로 저장했습니다. 장면 형식이 없어 장면은 추가하지 않았습니다.";
    }

    [RelayCommand] void RemoveReview(AiReview r) { Match.Reviews.Remove(r); Refresh(); changed(); }
    [RelayCommand] void OpenVideo() => main.OpenMedia(Match.Video);
    [RelayCommand] void OpenAudio() => main.OpenMedia(Match.Audio);

    public async Task Link(string file, bool isVideo)
    {
        if (isVideo) { Match.Video = file; Match.Rounds = []; Picture = null; } else Match.Audio = file;
        Refresh(); changed();
        if (isVideo) await ReadVideo();
    }

    [RelayCommand]
    async Task FetchRiot()
    {
        var s = main.Settings;
        if (s.RiotId.Trim() == "" || s.RiotKey.Trim() == "") { main.Status = "설정에서 Riot ID와 API 키를 먼저 입력하세요."; return; }
        await main.Work(async (report, stop) =>
        {
            report.Report("Riot에서 경기 찾는 중");
            var r = await new Core.Online.Riot(main.Http, s.RiotKey).Find(s.RiotId, Match.Played, stop);
            if (r is null) { main.Status = "같은 시간대의 경기를 찾지 못했습니다. 날짜를 확인하세요."; return; }
            Match.Riot = r; Match.Rank = r.Placement;
            Refresh(); changed();
            main.Status = $"최종 {r.Placement}위 결과를 가져왔습니다.";
        });
    }
}
