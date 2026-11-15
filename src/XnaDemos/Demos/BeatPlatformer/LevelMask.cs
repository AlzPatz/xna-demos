using XnaDemos.Framework;

namespace XnaDemos.Demos.BeatPlatformer;

/// <summary>
/// The per-pixel collision map read from level.png: one bool per pixel, true = solid.
/// BEPE.cs:169-181 copied the level texture into a uint[w,h] with GetData, and Player.cs:134 (and
/// :152, :162, :197, :208) treated a pixel as empty when it equalled 16777215 (0x00FFFFFF,
/// transparent white), which is how XNA 3.1 handed back transparent pixels. The PNG's transparent
/// pixels are (0,0,0,0) and its alpha is binary (assets/BeatPlatformer/MANIFEST.md,
/// docs/surveys/survey-B.md), so here alpha 0 = empty and any other alpha = solid.
/// </summary>
public sealed class LevelMask
{
    private readonly bool[] _solid;

    /// <param name="solid">width*height flags, rows top to bottom; true = solid.</param>
    public LevelMask(int width, int height, bool[] solid)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        if (solid.Length != width * height)
            throw new ArgumentException($"Expected {width * height} flags, got {solid.Length}.", nameof(solid));
        Width = width;
        Height = height;
        _solid = solid;
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Alpha 0 = empty, anything else = solid (see the class comment).</summary>
    public static LevelMask FromImage(Image image)
    {
        var solid = new bool[image.Width * image.Height];
        for (int i = 0; i < solid.Length; i++)
            solid[i] = image.Rgba[i * 4 + 3] != 0;
        return new LevelMask(image.Width, image.Height, solid);
    }

    /// <summary>True when (x, y) is inside the level and empty. Throws outside the level: callers guard.</summary>
    public bool IsEmpty(int x, int y)
    {
        if ((uint)x >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(x), x, "outside the level");
        if ((uint)y >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(y), y, "outside the level");
        return !_solid[y * Width + x];
    }
}
