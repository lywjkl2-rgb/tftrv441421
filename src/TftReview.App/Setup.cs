using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using TftReview.Core;
using TftReview.Core.Online;

namespace TftReview.App;

/// <summary>One file is the installer, the launcher and the app; which one depends on where it runs from.</summary>
[SupportedOSPlatform("windows")]
static class Setup
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int MessageBoxW(nint owner, string text, string title, uint type);
    public static void Tell(string text) => MessageBoxW(0, text, "TFT Review Lab", 0x40);
    static bool Ask(string text) => MessageBoxW(0, text, "TFT Review Lab", 0x24) == 6;

    public static Version Version => typeof(Setup).Assembly.GetName().Version is { } v ? new Version(v.Major, v.Minor, v.Build) : new Version(0, 0, 0);

    /// <summary>Returns true when the main window should open.</summary>
    public static bool ShouldOpen(AppPaths paths)
    {
        var self = Environment.ProcessPath!;
        bool Is(string path) => string.Equals(self, path, StringComparison.OrdinalIgnoreCase);
        var state = new Updater(new HttpClient(), paths, Version);
        if (Is(paths.Versioned(Version))) return true;
        if (Is(paths.Launcher)) { Launch(paths, state); return false; }

        bool installed = File.Exists(paths.Launcher) && File.Exists(paths.ActiveFile) && File.Exists(paths.Versioned(state.Active));
        if (installed && state.Active >= Version) { Launch(paths, state); return false; }
        if (!Ask(installed ? $"설치된 {state.Active} 버전을 {Version} 버전으로 업데이트할까요?" : $"TFT Review Lab {Version}을 설치할까요?\n\n설치 위치: {paths.Root}\n바탕 화면과 시작 메뉴에 바로 가기를 만듭니다."))
        {
            if (installed) Launch(paths, state);
            return false;
        }
        Install(paths, state);
        Shortcut(Environment.SpecialFolder.DesktopDirectory, paths);
        Shortcut(Environment.SpecialFolder.Programs, paths);
        Launch(paths, state);
        return false;
    }

    public static void Install(AppPaths paths, Updater state)
    {
        Directory.CreateDirectory(paths.Notes);
        var self = Environment.ProcessPath!;
        if (!File.Exists(paths.Launcher)) File.Copy(self, paths.Launcher);
        File.Copy(self, paths.Versioned(Version), true);
        if (!File.Exists(paths.ActiveFile) || state.Active < Version) state.Activate(Version);
    }

    static void Launch(AppPaths paths, Updater state)
    {
        try { Process.Start(paths.Versioned(state.Active)); }
        catch (System.ComponentModel.Win32Exception) when (state.Previous is { } old) { state.Activate(old); Process.Start(paths.Versioned(old)); }
    }

    static void Shortcut(Environment.SpecialFolder folder, AppPaths paths)
    {
        // Built through the shell's own automation object so no extra library is needed.
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic link = shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(folder), "TFT Review Lab.lnk"));
        link.TargetPath = paths.Launcher; link.WorkingDirectory = paths.Root; link.Save();
    }
}
