using Avalonia;
using TftReview.App.ViewModels;
using TftReview.Core;

namespace TftReview.App;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // The updater runs this before switching versions: draw nothing, change nothing, just prove that it starts.
        if (args.Contains("--health"))
        {
            BuildAvaloniaApp().SetupWithoutStarting();
            _ = new Views.MainWindow { DataContext = new MainViewModel(AppPaths.Default, live: false) };
            return 0;
        }
        if (OperatingSystem.IsWindows())
        {
            if (args.Contains("--selftest")) return SelfTest.Run(args);
            try { if (!Setup.ShouldOpen(AppPaths.Default)) return 0; }
            catch (Exception e) { Setup.Tell("시작하지 못했습니다.\n" + e.Message); return 1; }
            using var single = new Mutex(true, @"Local\TFTReviewLabDesktop", out bool first);
            if (!first) { Setup.Tell("이미 실행 중입니다."); return 0; }
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();
}
