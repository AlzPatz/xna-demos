using XnaDemos.Framework;

namespace XnaDemos.Demos.Toys.Ripple;

/// <summary>
/// Port of rippleSim, legacy/Fast2DRipple/Fast2DRippleProgram/Fast2DRippleProgram/Game1.cs:333-425:
/// a two-buffer height field. Each update writes (sum of the 4 neighbours)/2 - previous into the
/// back buffer, damps it by 1/64, and swaps. Edge cells are never written.
/// </summary>
public sealed class RippleSim
{
    /// <summary>Neighbour sum divisor. legacy Game1.cs:368</summary>
    public const float NeighbourDivisor = 2.0f;
    /// <summary>Damping: value -= value / 64. legacy Game1.cs:370</summary>
    public const float DampingDivisor = 64.0f;
    /// <summary>Green channel scale of the colour map. legacy Game1.cs:421</summary>
    public const int ColourScale = 200;

    private float[] _previous;

    public RippleSim(int width, int height, float baseHeight)
    {
        Width = width;
        Height = height;

        // legacy Game1.cs:347-355
        Current = new float[width * height];
        _previous = new float[width * height];
        for (int i = 0; i < width * height; i++)
        {
            Current[i] = baseHeight;
            _previous[i] = baseHeight;
        }
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>The buffer to view and disturb (the original's bufferframe1), row-major.</summary>
    public float[] Current { get; private set; }

    /// <summary>The other buffer (the original's bufferframe2): the field one update earlier.</summary>
    internal float[] Previous => _previous;

    /// <summary>legacy Game1.cs:358-380</summary>
    public void UpdateRipple()
    {
        int w = Width;
        var cur = Current;
        var next = _previous;
        for (int j = 1; j < Height - 1; j++)
        {
            for (int i = 1; i < w - 1; i++)
            {
                int k = (j * w) + i;
                next[k] = ((cur[k - 1] + cur[k + 1] + cur[k - w] + cur[k + w]) / NeighbourDivisor) - next[k];
                next[k] -= next[k] / DampingDivisor;
            }
        }

        // Flip buffers. legacy Game1.cs:375-377
        _previous = cur;
        Current = next;
    }

    /// <summary>
    /// legacy Game1.cs:418-423: blue below <paramref name="min"/>, white above <paramref name="max"/>,
    /// otherwise (0, (int)((n-min)/(max-min)*200), 255).
    /// </summary>
    public static Colour ConvertNumberToRGB(float number, float max, float min)
    {
        if (number < min) return new Colour(0, 0, 255, 255);
        if (number > max) return new Colour(255, 255, 255, 255);

        int scalednumber = (int)(((number - min) / (max - min)) * ColourScale);
        return Colour.FromBytes(0, scalednumber, 255);
    }
}
