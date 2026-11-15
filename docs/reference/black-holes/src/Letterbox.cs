namespace GameTest;

/// <summary>Where the fixed virtual surface goes inside the window: scaled with aspect kept and centred.</summary>
public readonly record struct LetterboxRect(int X, int Y, int Width, int Height);

public static class Letterbox
{
    public const int VirtualWidth = 1024;
    public const int VirtualHeight = 768;

    /// <summary>Scale = min(w/1024, h/768); the rest of the window is black bars.</summary>
    public static LetterboxRect Compute(int windowWidth, int windowHeight)
    {
        if (windowWidth <= 0 || windowHeight <= 0) return new LetterboxRect(0, 0, 0, 0);

        float scale = Math.Min(windowWidth / (float)VirtualWidth, windowHeight / (float)VirtualHeight);
        int w = Math.Clamp((int)MathF.Round(VirtualWidth * scale), 1, windowWidth);
        int h = Math.Clamp((int)MathF.Round(VirtualHeight * scale), 1, windowHeight);
        return new LetterboxRect((windowWidth - w) / 2, (windowHeight - h) / 2, w, h);
    }
}
