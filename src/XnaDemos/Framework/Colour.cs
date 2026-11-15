namespace XnaDemos.Framework;

/// <summary>
/// An 8-bit RGBA colour, as XNA's Color. Named colours are XNA's exact bytes (the host library's
/// own named colours are 2-decimal approximations, so they are not used).
/// </summary>
public readonly record struct Colour(byte R, byte G, byte B, byte A)
{
    /// <summary>Clamps each channel to 0..255.</summary>
    public static Colour FromBytes(int r, int g, int b, int a = 255) =>
        new((byte)Math.Clamp(r, 0, 255), (byte)Math.Clamp(g, 0, 255), (byte)Math.Clamp(b, 0, 255), (byte)Math.Clamp(a, 0, 255));

    public static readonly Colour White = new(255, 255, 255, 255);
    public static readonly Colour Black = new(0, 0, 0, 255);
    public static readonly Colour Red = new(255, 0, 0, 255);
    public static readonly Colour Green = new(0, 128, 0, 255);
    public static readonly Colour Blue = new(0, 0, 255, 255);
    public static readonly Colour Yellow = new(255, 255, 0, 255);
    public static readonly Colour Orange = new(255, 165, 0, 255);
    public static readonly Colour CornflowerBlue = new(100, 149, 237, 255);
    public static readonly Colour Gray = new(128, 128, 128, 255);
    public static readonly Colour LightGray = new(211, 211, 211, 255);
    public static readonly Colour DarkGray = new(169, 169, 169, 255);
    public static readonly Colour Transparent = new(0, 0, 0, 0);

    /// <summary>
    /// <c>Color * float</c>: every channel, alpha included, scaled, truncated and clamped
    /// (MonoGame's Color.Multiply; assumed to match XNA 4).
    /// </summary>
    public static Colour operator *(Colour c, float f) => FromBytes(
        (int)(c.R * f), (int)(c.G * f), (int)(c.B * f), (int)(c.A * f));

    public Colour WithAlpha(byte a) => new(R, G, B, a);
}
