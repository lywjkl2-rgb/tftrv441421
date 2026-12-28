using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace TftReview.Core.Windows;

public sealed record CaptureTarget(nint Handle, uint ProcessId, string Title, bool IsGame)
{
    public static CaptureTarget Desktop { get; } = new(0, 0, "주 모니터 전체 화면", false);
    public bool IsDesktop => Handle == 0;
    [SupportedOSPlatform("windows")] public bool IsAlive => NativeWindows.IsAlive(this);
    [SupportedOSPlatform("windows")] public bool IsMinimized => NativeWindows.IsIconic(Handle);
    [SupportedOSPlatform("windows")] public (int Width, int Height) ClientSize() => NativeWindows.ClientSize(Handle);
    public override string ToString() => Title;
}

[SupportedOSPlatform("windows")]
public static partial class NativeWindows
{
    delegate bool EnumCallback(nint window, nint arg);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback callback, nint arg);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] internal static extern bool IsIconic(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(nint window, [Out] char[] text, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint window, [Out] char[] text, int size);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll")] static extern bool GetClientRect(nint window, out Rect rect);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);

    static string Text(Func<nint, char[], int, int> read, nint window) { var b = new char[512]; return new string(b, 0, Math.Max(0, read(window, b, b.Length))); }

    public static bool IsAlive(CaptureTarget t) => GetWindowThreadProcessId(t.Handle, out uint pid) != 0 && pid == t.ProcessId && IsWindowVisible(t.Handle);
    public static (int, int) PrimaryScreen() => (GetSystemMetrics(0), GetSystemMetrics(1));
    public static CaptureTarget FromHandle(nint window) { GetWindowThreadProcessId(window, out uint pid); return new(window, pid, Text(GetWindowText, window), false); }

    public static (int Width, int Height) ClientSize(nint window) =>
        GetClientRect(window, out var r) && r.Right > 1 && r.Bottom > 1 ? (r.Right, r.Bottom) : throw new InvalidOperationException("창 크기를 확인할 수 없습니다.");

    /// <summary>Visible windows, game first. The lobby client is a different process and is not marked as the game.</summary>
    public static List<CaptureTarget> List()
    {
        var found = new List<CaptureTarget>();
        EnumCallback visit = (window, _) =>
        {
            GetWindowThreadProcessId(window, out uint pid);
            if (pid == Environment.ProcessId || !IsWindowVisible(window) || IsIconic(window)) return true;
            string title = Text(GetWindowText, window), type = Text(GetClassName, window), process = "";
            if (title.Length == 0 && type != "RiotWindowClass") return true;
            try { using var p = Process.GetProcessById((int)pid); process = p.ProcessName; } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { }
            bool game = process.Equals("League of Legends", StringComparison.OrdinalIgnoreCase) || (type == "RiotWindowClass" && title.Contains("League of Legends", StringComparison.OrdinalIgnoreCase));
            found.Add(new CaptureTarget(window, pid, game ? "TFT 게임 창" : $"{title} · {process}", game));
            return true;
        };
        EnumWindows(visit, 0);
        GC.KeepAlive(visit);
        return found.OrderByDescending(t => t.IsGame).ToList();
    }
}

/// <summary>Copies one window's own pixels, even when other windows cover it, and feeds them to the encoder.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowPump : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct BitmapInfo { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, XPels, YPels, Used, Important, Colors; }

    [DllImport("gdi32.dll")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] static extern nint CreateDIBSection(nint dc, ref BitmapInfo info, uint usage, out nint bits, nint section, uint offset);
    [DllImport("gdi32.dll")] static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(nint dc);
    [DllImport("user32.dll")] static extern bool PrintWindow(nint window, nint dc, uint flags);

    readonly nint dc, bitmap, previous, bits;
    public byte[] Pixels { get; }

    public WindowPump(int width, int height)
    {
        var info = new BitmapInfo { Size = 40, Width = width, Height = -height, Planes = 1, Bits = 32 };
        dc = CreateCompatibleDC(0);
        bitmap = CreateDIBSection(dc, ref info, 0, out bits, 0, 0);
        if (dc == 0 || bitmap == 0) throw new InvalidOperationException("화면 버퍼를 만들지 못했습니다.");
        previous = SelectObject(dc, bitmap);
        Pixels = new byte[checked(width * height * 4)];
    }

    public void Copy(nint window)
    {
        if (!PrintWindow(window, dc, 3)) throw new InvalidOperationException("이 창은 호환 모드를 지원하지 않습니다.");
        Marshal.Copy(bits, Pixels, 0, Pixels.Length);
    }

    public void Dispose() { SelectObject(dc, previous); DeleteObject(bitmap); DeleteDC(dc); }

    public static void Run(CaptureTarget target, (int Width, int Height) size, Process encoder, CancellationToken stop)
    {
        using var pump = new WindowPump(size.Width, size.Height);
        using var pipe = encoder.StandardInput.BaseStream;
        var clock = Stopwatch.StartNew();
        long frames = 0;
        while (!stop.IsCancellationRequested && !encoder.HasExited && target.IsAlive && !target.IsMinimized)
        {
            pump.Copy(target.Handle);
            // Repeat the picture when copying was slow so the video keeps real time.
            do { pipe.Write(pump.Pixels); frames++; } while (!stop.IsCancellationRequested && frames * 1000 / 15 < clock.ElapsedMilliseconds - 66);
            long wait = frames * 1000 / 15 - clock.ElapsedMilliseconds;
            if (wait > 0) stop.WaitHandle.WaitOne((int)wait);
        }
    }
}
