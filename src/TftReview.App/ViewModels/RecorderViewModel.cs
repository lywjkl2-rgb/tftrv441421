using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TftReview.Core;
using TftReview.Core.Media;
using TftReview.Core.Windows;

namespace TftReview.App.ViewModels;

public sealed partial class RecorderViewModel(MainViewModel main) : ObservableObject
{
    const string NoMic = "마이크 없음";
    static readonly CaptureTarget Auto = new(-1, 0, "TFT 게임 창 자동 감지", true);
    Recording? running;
    CancellationTokenSource? waiting;
    bool stopAsked;

    public ObservableCollection<CaptureTarget> Targets { get; } = [Auto];
    public ObservableCollection<string> Microphones { get; } = [NoMic];

    [ObservableProperty] CaptureTarget target = Auto;
    [ObservableProperty] string microphone = NoMic;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsIdle), nameof(StartText))] bool isBusy;
    [ObservableProperty] bool isRecording;
    [ObservableProperty] string message = "게임을 시작하기 전에 녹화를 눌러 두면 게임 창이 열릴 때 자동으로 시작합니다.";
    [ObservableProperty] string clock = "";
    [ObservableProperty] bool confirmDesktop;

    public bool IsIdle => !IsBusy;
    public string StartText => IsBusy ? "진행 중" : "녹화 시작";
    public bool Compatible { get => main.Settings.Compatible; set { main.Settings.Compatible = value; main.SaveSettings(); } }
    public bool KeepWaiting { get => main.Settings.KeepWaiting; set { main.Settings.KeepWaiting = value; main.SaveSettings(); } }
    static string ErrorFile => Path.Combine(AppPaths.Recordings, "recording-error.txt");

    partial void OnMicrophoneChanged(string value)
    {
        if (value is null) { Microphone = NoMic; return; }
        if (Core.Media.Microphones.IsVirtual(value)) Message = "가상 장치입니다. 목소리를 녹음하려면 실제 마이크를 고르세요.";
        if (IsIdle && Microphones.Count > 1) { main.Settings.Microphone = value; main.SaveSettings(); }
    }
    partial void OnTargetChanged(CaptureTarget value) { ConfirmDesktop = false; if (value is null) Target = Auto; }

    [RelayCommand]
    public async Task Refresh()
    {
        if (!OperatingSystem.IsWindows() || IsBusy) return;
        var before = Target;
        Targets.Clear(); Targets.Add(Auto);
        foreach (var t in NativeWindows.List()) Targets.Add(t);
        Targets.Add(CaptureTarget.Desktop);
        Target = Targets.FirstOrDefault(t => t.Handle == before.Handle && t.ProcessId == before.ProcessId) ?? Auto;
        if (!main.Ffmpeg.Installed) return;
        try
        {
            var found = await Core.Media.Microphones.List(main.Ffmpeg, default);
            var wanted = main.Settings.Microphone;
            Microphones.Clear(); foreach (var m in found) Microphones.Add(m);
            Microphones.Add(NoMic);
            Microphone = Microphones.Contains(wanted) ? wanted : found.FirstOrDefault(m => !Core.Media.Microphones.IsVirtual(m)) ?? NoMic;
        }
        catch (Exception e) { Message = "마이크 목록을 읽지 못했습니다. " + e.Message; }
    }

    [RelayCommand] Task Start() => Go(false);
    [RelayCommand] Task Test() => Go(true);

    [RelayCommand]
    void Stop()
    {
        stopAsked = true;
        waiting?.Cancel();
        if (OperatingSystem.IsWindows()) running?.Stop();
        Message = running is null ? "대기를 취소했습니다." : "녹화 파일을 저장하는 중";
    }

    async Task Go(bool trial)
    {
        if (!OperatingSystem.IsWindows()) { Message = "녹화는 Windows에서만 됩니다."; return; }
        if (IsBusy) return;
        if (Target.IsDesktop && !ConfirmDesktop) { ConfirmDesktop = true; Message = "모니터 전체를 녹화하면 다른 앱과 알림도 함께 찍힙니다. 계속하려면 한 번 더 누르세요."; return; }
        IsBusy = true; stopAsked = false;
        string? play = null;
        try
        {
            if (!main.Ffmpeg.Installed) { if (!await main.EnsureEngine()) { Message = main.Status; return; } }
            Directory.CreateDirectory(AppPaths.Recordings);
            bool again;
            do
            {
                again = false;
                var window = Target;
                if (window == Auto)
                {
                    Message = "게임 창을 기다리는 중입니다. 아직 녹화하지 않습니다.";
                    waiting = new CancellationTokenSource();
                    CaptureTarget? game;
                    while ((game = NativeWindows.List().FirstOrDefault(t => t.IsGame)) is null)
                    {
                        try { await Task.Delay(900, waiting.Token); } catch (OperationCanceledException) { return; }
                    }
                    window = game;
                }
                if (stopAsked) return;
                var began = DateTime.Now;
                var file = Path.Combine(AppPaths.Recordings, $"{(trial ? "Test" : "TFT")}-{began:yyyyMMdd-HHmmss}.mp4");
                running = new Recording();
                running.Progress += (t, size) => Avalonia.Threading.Dispatcher.UIThread.Post(() => { Clock = $"{t:hh\\:mm\\:ss}"; if (!stopAsked) Message = $"{(trial ? "10초 테스트 중" : "녹화 중")} · {size / 1048576.0:0.0}MB · {(Microphone == NoMic ? "화면만" : "마이크 포함")}"; });
                IsRecording = true;
                var result = await running.Run(main.Ffmpeg, new(window, Microphone == NoMic ? null : Microphone, Compatible, trial, file), ErrorFile);
                running = null; IsRecording = false; Clock = "";
                if (trial) { Message = "테스트를 마쳤습니다. 열린 영상에서 화면과 목소리를 확인하세요."; play = result.File; }
                else
                {
                    Message = $"{result.Length:hh\\:mm\\:ss} 녹화를 저장했습니다. {result.Reason}".Trim();
                    again = KeepWaiting && Target == Auto && !stopAsked;
                    await main.AddRecording(result.File, began, show: !again);
                }
            } while (again);
        }
        catch (Exception e) { Message = e.Message; }
        finally { running = null; waiting = null; IsRecording = false; IsBusy = false; Clock = ""; ConfirmDesktop = false; }
        if (play is not null) main.OpenMedia(play);
    }

    [RelayCommand] void OpenFolder() { Directory.CreateDirectory(AppPaths.Recordings); MainViewModel.Open(AppPaths.Recordings); }
    [RelayCommand] void OpenError() { if (File.Exists(ErrorFile)) MainViewModel.Open(ErrorFile); else Message = "저장된 오류가 없습니다."; }
}
