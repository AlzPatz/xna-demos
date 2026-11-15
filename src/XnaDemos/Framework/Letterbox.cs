using System.Drawing;
using System.Numerics;

namespace XnaDemos.Framework;

/// <summary>Where the virtual surface goes inside the window: scaled with aspect kept and centred.</summary>
public readonly record struct LetterboxRect(int X, int Y, int Width, int Height);

public static class Letterbox
{
    /// <summary>Scale = min(w/virtualW, h/virtualH); the rest of the window is black bars.</summary>
    public static LetterboxRect Compute(int windowWidth, int windowHeight, int virtualWidth, int virtualHeight)
    {
        if (windowWidth <= 0 || windowHeight <= 0 || virtualWidth <= 0 || virtualHeight <= 0)
            return new LetterboxRect(0, 0, 0, 0);

        float scale = Math.Min(windowWidth / (float)virtualWidth, windowHeight / (float)virtualHeight);
        int w = Math.Clamp((int)MathF.Round(virtualWidth * scale), 1, windowWidth);
        int h = Math.Clamp((int)MathF.Round(virtualHeight * scale), 1, windowHeight);
        return new LetterboxRect((windowWidth - w) / 2, (windowHeight - h) / 2, w, h);
    }

    /// <summary>Window pixels to virtual pixels: (p - rect origin) * virtual / rect size.</summary>
    public static Vector2 WindowToVirtual(Vector2 windowPx, LetterboxRect r, Size virtualSize)
    {
        if (r.Width <= 0 || r.Height <= 0) return Vector2.Zero;
        return new Vector2(
            (windowPx.X - r.X) * virtualSize.Width / r.Width,
            (windowPx.Y - r.Y) * virtualSize.Height / r.Height);
    }
}
