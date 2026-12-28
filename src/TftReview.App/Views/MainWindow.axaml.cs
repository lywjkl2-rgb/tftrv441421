using Avalonia.Controls;
using TftReview.App.ViewModels;

namespace TftReview.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Closing += (_, e) =>
        {
            if (DataContext is not MainViewModel vm) return;
            if (vm.Recorder.IsRecording) { e.Cancel = true; vm.Page = "record"; vm.Recorder.Message = "녹화 중입니다. 녹화를 끝낸 뒤 닫아 주세요."; return; }
            if (vm.Pending && !vm.Save()) e.Cancel = true;
        };
    }

    // Clicking the already selected match returns to it from another page.
    void OpenMatch(object? sender, Avalonia.Input.TappedEventArgs e) { if (DataContext is MainViewModel vm) vm.ShowSelectedCommand.Execute(null); }
}
