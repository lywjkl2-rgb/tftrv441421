using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using TftReview.App.ViewModels;

namespace TftReview.App.Views;

public partial class MatchView : UserControl
{
    public MatchView() => InitializeComponent();

    async Task Pick(bool video)
    {
        if (DataContext is not MatchViewModel vm || TopLevel.GetTopLevel(this) is not { } top) return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = video ? "경기 영상 연결" : "음성 연결",
            FileTypeFilter = [video ? new("영상") { Patterns = ["*.mp4", "*.mkv", "*.webm", "*.mov", "*.avi"] } : new("음성") { Patterns = ["*.wav", "*.mp3", "*.m4a", "*.aac", "*.ogg"] }],
        });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path) await vm.Link(path, video);
    }

    async void PickVideo(object? sender, RoutedEventArgs e) => await Pick(true);
    async void PickAudio(object? sender, RoutedEventArgs e) => await Pick(false);
}
