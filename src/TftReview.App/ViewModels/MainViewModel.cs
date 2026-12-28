using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TftReview.Core;
using TftReview.Core.Media;
using TftReview.Core.Online;

namespace TftReview.App.ViewModels;

public sealed record Bar(string Name, string Value, double Width, string Tip);
public sealed record DeckRow(string Deck, string Games, string Average);

public sealed partial class MainViewModel : ObservableObject
{
    readonly AppPaths paths;
    readonly Library library;
    readonly Updater updater;
    readonly DispatcherTimer? saver;
    readonly List<MatchViewModel> all;
    CancellationTokenSource? job;
    bool filtering;
    Updater.Release? release;

    public HttpClient Http { get; } = new() { Timeout = Timeout.InfiniteTimeSpan };
    public Ffmpeg Ffmpeg { get; }
    public Settings Settings { get; }
    public RecorderViewModel Recorder { get; }
    public ObservableCollection<MatchViewModel> Matches { get; } = [];

    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowMatch), nameof(ShowEmpty), nameof(ShowRecorder), nameof(ShowStats), nameof(ShowTraining), nameof(ShowSettings))] string page = "match";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowMatch), nameof(ShowEmpty))] MatchViewModel? selected;
    [ObservableProperty] string search = "";
    [ObservableProperty] string status = "";
    [ObservableProperty] bool isWorking;
    [ObservableProperty] string workText = "";
    [ObservableProperty] string updateText = "";
    [ObservableProperty] bool confirmDelete;

    public bool ShowMatch => Page == "match" && Selected is not null;
    public bool ShowEmpty => Page == "match" && Selected is null;
    public bool ShowRecorder => Page == "record";
    public bool ShowStats => Page == "stats";
    public bool ShowTraining => Page == "training";
    public bool ShowSettings => Page == "settings";
    public string VersionText { get; } = typeof(MainViewModel).Assembly.GetName().Version!.ToString(3);

    public MainViewModel(AppPaths paths, bool live, Ffmpeg? engine = null)
    {
        this.paths = paths;
        library = Library.Open(paths.Notes);
        Settings = Settings.Load(paths.Settings);
        Ffmpeg = engine ?? Ffmpeg.In(paths.Root);
        updater = new Updater(Http, paths, Version.Parse(VersionText));
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("TFTReviewLab");
        Recorder = new RecorderViewModel(this);
        all = library.Matches.OrderByDescending(m => m.Played).Select(m => new MatchViewModel(m, this)).ToList();
        Filter();
        Selected = Matches.FirstOrDefault();
        Status = library.Notice;
        if (!live) return;
        saver = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        saver.Tick += (_, _) => Save();
        _ = CheckUpdate(true);
    }

    // ---- storage ----
    public void Changed(MatchViewModel m) { saver?.Stop(); saver?.Start(); if (saver is not null) Status = "저장하는 중"; }

    public bool Save()
    {
        saver?.Stop();
        try { library.Save(); Status = $"자동 저장됨 · {DateTime.Now:HH:mm:ss}"; return true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Status = "저장하지 못했습니다. " + e.Message; saver?.Start(); return false; }
    }

    public bool Pending => saver?.IsEnabled == true;
    public void SaveSettings() { try { Settings.Save(paths.Settings); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Status = "설정을 저장하지 못했습니다. " + e.Message; } }

    // ---- matches ----
    void Filter()
    {
        var keep = Selected;
        var q = Search.Trim();
        filtering = true; // Refilling the list moves the selection, which must not switch pages.
        Matches.Clear();
        foreach (var m in all) if (q == "" || $"{m.Deck} {m.Style} {m.Notes} {m.Goal}".Contains(q, StringComparison.CurrentCultureIgnoreCase)) Matches.Add(m);
        Selected = keep is not null && Matches.Contains(keep) ? keep : Matches.FirstOrDefault();
        filtering = false;
    }
    partial void OnSearchChanged(string value) => Filter();
    partial void OnSelectedChanged(MatchViewModel? value) { ConfirmDelete = false; if (value is not null && !filtering) Page = "match"; }
    partial void OnPageChanged(string value)
    {
        if (value == "stats") RefreshStats();
        if (value == "training" && Question is null) NextQuestion();
        if (value == "record") _ = Recorder.Refresh();
    }

    MatchViewModel Add(Match m)
    {
        library.Matches.Add(m);
        var vm = new MatchViewModel(m, this);
        all.Insert(0, vm); Search = ""; Filter();
        return vm;
    }

    [RelayCommand] void NewMatch() { var vm = Add(new Match()); Selected = vm; Page = "match"; Changed(vm); }

    [RelayCommand]
    void DeleteMatch()
    {
        if (Selected is not { } m) return;
        if (!ConfirmDelete) { ConfirmDelete = true; return; }
        library.Matches.Remove(m.Match); all.Remove(m);
        Selected = null; Filter(); Save(); Status = "경기 기록을 삭제했습니다. 영상 파일은 그대로 있습니다.";
    }
    [RelayCommand] void CancelDelete() => ConfirmDelete = false;

    public async Task AddRecording(string file, DateTime began, bool show)
    {
        var vm = Add(new Match { Played = began, Video = file });
        Save();
        if (show) { Selected = vm; Page = "match"; }
        if (!IsWorking) await vm.ReadVideoCommand.ExecuteAsync(null);
    }

    [RelayCommand] void Go(string to) => Page = to;
    [RelayCommand] void ShowSelected() { Page = "match"; }

    // ---- long jobs, one at a time ----
    public async Task Work(Func<IProgress<string>, CancellationToken, Task> action)
    {
        if (IsWorking) { Status = "진행 중인 작업이 끝난 뒤 다시 시도하세요."; return; }
        job = new CancellationTokenSource(); IsWorking = true; WorkText = "준비 중";
        try
        {
            var report = new Progress<string>(t => WorkText = t);
            if (!Ffmpeg.Installed) await Ffmpeg.Install(Http, report, job.Token);
            await action(report, job.Token);
        }
        catch (OperationCanceledException) { Status = "작업을 취소했습니다."; }
        catch (HttpRequestException e) { Status = "인터넷에 연결하지 못했습니다. " + e.Message; }
        catch (Exception e) { Status = e.Message; }
        finally { IsWorking = false; job.Dispose(); job = null; }
    }
    [RelayCommand] void CancelWork() => job?.Cancel();
    public async Task<bool> EnsureEngine() { await Work((_, _) => Task.CompletedTask); return Ffmpeg.Installed; }

    // ---- files ----
    public static void Open(string path) { try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { } }
    public static void Reveal(string file) { if (OperatingSystem.IsWindows()) Process.Start("explorer.exe", $"/select,\"{file}\""); }
    static readonly string[] Media = [".mp4", ".webm", ".mkv", ".mov", ".avi", ".wav", ".mp3", ".m4a", ".aac", ".ogg"];
    public void OpenMedia(string path)
    {
        if (!File.Exists(path)) Status = "연결된 파일을 찾을 수 없습니다.";
        else if (Media.Contains(Path.GetExtension(path).ToLowerInvariant())) Open(path);
    }
    [RelayCommand] void OpenNotes() { Directory.CreateDirectory(paths.Notes); Open(paths.Notes); }
    [RelayCommand] void OpenRiotSite() => Open("https://developer.riotgames.com/");

    // ---- statistics ----
    const double BarSpace = 300;
    [ObservableProperty] Stats? stats;
    public string AverageText => Stats?.Average is { } v ? $"{v:0.0}위" : "–";
    public string TopFourText => Stats?.TopFour is { } v ? $"{v:0}%" : "–";
    public string RecentText => Stats?.RecentAverage is { } v ? $"{v:0.0}위" : "–";
    public string CountText => Stats is { } s ? $"{s.Total}경기" + (s.Total > s.Ranked ? $" (등수 미입력 {s.Total - s.Ranked})" : "") : "";
    public ObservableCollection<Bar> PlacementBars { get; } = [];
    public ObservableCollection<Bar> MistakeBars { get; } = [];
    public ObservableCollection<DeckRow> DeckRows { get; } = [];
    public bool NoMistakes => MistakeBars.Count == 0;

    void RefreshStats()
    {
        var s = Stats = new Stats(library.Matches);
        double most = Math.Max(1, s.Placements.Max()), worst = Math.Max(1, s.Mistakes.Count == 0 ? 1 : s.Mistakes[0].Value);
        PlacementBars.Clear(); for (int i = 0; i < 8; i++) PlacementBars.Add(new Bar($"{i + 1}위", $"{s.Placements[i]}", BarSpace * s.Placements[i] / most, $"{i + 1}위 {s.Placements[i]}경기, 전체의 {(s.Ranked == 0 ? 0 : 100.0 * s.Placements[i] / s.Ranked):0}%"));
        MistakeBars.Clear(); foreach (var m in s.Mistakes) MistakeBars.Add(new Bar(m.Name, $"{m.Value}", BarSpace * m.Value / worst, $"{m.Name} {m.Value}번, 기록한 실수의 {m.Share:0}%"));
        DeckRows.Clear(); foreach (var d in s.Decks.Take(10)) DeckRows.Add(new DeckRow(d.Deck, $"{d.Games}경기", $"평균 {d.Average:0.0}위"));
        foreach (var n in new[] { nameof(AverageText), nameof(TopFourText), nameof(RecentText), nameof(CountText), nameof(NoMistakes) }) OnPropertyChanged(n);
    }

    // ---- training ----
    [ObservableProperty, NotifyPropertyChangedFor(nameof(NoQuestion), nameof(HasQuestion))] Scene? question;
    [ObservableProperty] bool revealed;
    [ObservableProperty] string attempt = "";
    public bool NoQuestion => Question is null;
    public bool HasQuestion => Question is not null;
    [RelayCommand] void Reveal() => Revealed = true;
    [RelayCommand]
    void NextQuestion()
    {
        var pool = library.Matches.SelectMany(m => m.Scenes).Where(s => s.State.Trim() != "" && s.Alternative.Trim() != "").ToList();
        if (pool.Count > 1 && Question is { } last) pool.Remove(last);
        Revealed = false; Attempt = "";
        Question = pool.Count == 0 ? null : pool[Random.Shared.Next(pool.Count)];
    }

    // ---- settings and updates ----
    public string RiotId { get => Settings.RiotId; set { Settings.RiotId = value ?? ""; SaveSettings(); } }
    public string RiotKey { get => Settings.RiotKey; set { Settings.RiotKey = value ?? ""; SaveSettings(); } }
    public bool CanUpdate => release is not null;

    [RelayCommand] Task CheckNow() => CheckUpdate(false);
    async Task CheckUpdate(bool quiet)
    {
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            release = await updater.Check(limit.Token);
            UpdateText = release is null ? quiet ? "" : "최신 버전입니다." : $"{release.Version} 버전이 나왔습니다.";
        }
        catch (Exception) { if (!quiet) UpdateText = "업데이트를 확인하지 못했습니다. 인터넷 연결을 확인하세요."; }
        OnPropertyChanged(nameof(CanUpdate));
    }

    [RelayCommand]
    async Task Update()
    {
        if (release is not { } r || Recorder.IsBusy) { UpdateText = "녹화를 마친 뒤 업데이트하세요."; return; }
        await Work(async (report, stop) => { await updater.Install(r, report, stop); release = null; UpdateText = $"{r.Version} 버전을 설치했습니다. 앱을 다시 실행하면 적용됩니다."; Status = UpdateText; });
        OnPropertyChanged(nameof(CanUpdate));
    }

    [RelayCommand]
    async Task RestoreVersion()
    {
        try { var v = updater.Previous; await updater.Restore(default); UpdateText = $"다음 실행부터 {v} 버전으로 돌아갑니다."; }
        catch (Exception e) { UpdateText = e.Message; }
    }
}
