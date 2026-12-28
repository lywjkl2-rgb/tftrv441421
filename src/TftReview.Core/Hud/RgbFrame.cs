namespace TftReview.Core.Hud;

/// <summary>A frame scaled to 720 pixels high, three bytes per pixel.</summary>
public sealed record RgbFrame(int Width, int Height, byte[] Pixels)
{
    public (byte R, byte G, byte B) At(int x, int y)
    {
        int i = (y * Width + x) * 3;
        return (Pixels[i], Pixels[i + 1], Pixels[i + 2]);
    }

    /// <summary>Darkest channel: keeps cream text bright and suppresses gold icons and coloured art.</summary>
    public int Ink(int x, int y)
    {
        int i = (y * Width + x) * 3;
        return Math.Min(Pixels[i], Math.Min(Pixels[i + 1], Pixels[i + 2]));
    }
}
