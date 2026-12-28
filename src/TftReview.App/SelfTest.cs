using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using TftReview.App.ViewModels;
using TftReview.Core;
using TftReview.Core.Media;
using TftReview.Core.Online;
using TftReview.Core.Windows;

namespace TftReview.App;

/// <summary>Checks that need real Windows: installing, copying a covered window, and recording it. Used by the build.</summary>
[SupportedOSPlatform("windows")]
static class SelfTest
{
    public static int Run(string[] args)
    {
        string root = Directory.CreateTempSubdirectory("tft-selftest").FullName, log = "selftest.txt";
        int code = 1;
        Program.BuildAvaloniaApp().SetupWithoutStarting();
        Dispatcher.UIThread.Post(async () =>
        {
            try { await Check(new AppPaths(root), args.SkipWhile(a => a != "--engine").Skip(1).FirstOrDefault()); File.WriteAllText(log, "ok"); code = 0; }
            catch (Exception e) { File.WriteAllText(log, e.ToString()); }
            finally { Dispatcher.UIThread.BeginInvokeShutdown(DispatcherPriority.Normal); }
        });
        Dispatcher.UIThread.MainLoop(CancellationToken.None);
        try { Directory.Delete(root, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return code;
    }

    static void Require(bool ok, string what) { if (!ok) throw new Exception(what); }

    static async Task Check(AppPaths paths, string? engine)
    {
        var state = new Updater(new HttpClient(), paths, Setup.Version);
        Setup.Install(paths, state);
        Require(File.Exists(paths.Launcher) && File.Exists(paths.Versioned(Setup.Version)) && state.Active == Setup.Version, "install");

        var main = new Views.MainWindow { DataContext = new MainViewModel(paths, live: false) };
        main.Show(); await Task.Delay(800); main.Close();

        var window = new Window { Width = 640, Height = 360, Position = new PixelPoint(60, 60), WindowStartupLocation = WindowStartupLocation.Manual, Background = Brushes.Lime, Title = "Capture test" };
        window.Show(); await Task.Delay(500);
        var cover = new Window { Width = 800, Height = 500, Position = new PixelPoint(0, 0), WindowStartupLocation = WindowStartupLocation.Manual, Background = Brushes.Red, Topmost = true };
        cover.Show(); await Task.Delay(500);
        var target = NativeWindows.FromHandle(window.TryGetPlatformHandle()!.Handle);
        var size = target.ClientSize();
        using (var pump = new WindowPump(size.Width, size.Height))
        {
            pump.Copy(target.Handle);
            int i = (size.Height / 2 * size.Width + size.Width / 2) * 4;
            Require(pump.Pixels[i + 1] > 180 && pump.Pixels[i + 2] < 60, $"covered window: g={pump.Pixels[i + 1]} r={pump.Pixels[i + 2]}");
        }
        if (engine is null) return;

        var ffmpeg = new Ffmpeg(engine);
        var recording = new Recording();
        var file = Path.Combine(paths.Root, "window.mp4");
        var done = recording.Run(ffmpeg, new RecordingOptions(target, null, Compatible: true, Trial: false, file), Path.Combine(paths.Root, "error.txt"));
        await Task.Delay(3000);
        recording.Stop();
        var result = await done.WaitAsync(TimeSpan.FromSeconds(15));
        Require(result.Reason == "" && (await ffmpeg.Probe(file, default)).Seconds is > 1.5 and < 6, "recording length");

        // Closing the game window has to end the recording by itself.
        file = Path.Combine(paths.Root, "closed.mp4");
        done = new Recording().Run(ffmpeg, new RecordingOptions(target, null, Compatible: true, Trial: false, file), Path.Combine(paths.Root, "error.txt"));
        await Task.Delay(2500);
        window.Close();
        result = await done.WaitAsync(TimeSpan.FromSeconds(15));
        Require(result.Reason.Contains("닫혀"), "close reason: " + result.Reason);
        cover.Close();
    }
}
