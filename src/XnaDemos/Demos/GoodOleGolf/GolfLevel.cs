using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.GoodOleGolf;

/// <summary>
/// The collision mask colours (legacy/GoodOleGolf/GoodOleGolf/GoodOleGolf/GlobalVariables.cs:22-28).
/// XNA's <c>new Color(r, g, b)</c> has alpha 255, so each is (r, g, b, 255). The hole is (0,255,0),
/// not XNA's named Green (0,128,0).
/// </summary>
public static class GolfColours
{
    /// <summary>Ground. GlobalVariables.cs:22.</summary>
    public static readonly Colour Black = new(0, 0, 0, 255);
    /// <summary>Water hazard. GlobalVariables.cs:23.</summary>
    public static readonly Colour WaterBlue = new(0, 0, 255, 255);
    /// <summary>Sand: stops the ball dead. GlobalVariables.cs:24.</summary>
    public static readonly Colour SandYellow = new(255, 255, 0, 255);
    /// <summary>The hole. GlobalVariables.cs:25.</summary>
    public static readonly Colour HoleGreen = new(0, 255, 0, 255);
    /// <summary>The green (solid, no special rule). GlobalVariables.cs:26.</summary>
    public static readonly Colour GreenGreen = new(14, 71, 31, 255);
    /// <summary>Open air (navy), non-colliding. GlobalVariables.cs:27.</summary>
    public static readonly Colour ClearSpace = new(0, 0, 64, 255);
    /// <summary>The flag, non-colliding. GlobalVariables.cs:28.</summary>
    public static readonly Colour WhiteObject = new(255, 255, 255, 255);

    /// <summary>A pixel collides unless it is air or white (GolfBall.cs:132, :166, :223).</summary>
    public static bool Collides(Colour c) => c != ClearSpace && c != WhiteObject;
}

/// <summary>
/// One hole: its picture is both the art and the collision mask (level.cs:25-43, Game1.cs:131-150).
/// </summary>
public sealed class GolfLevel
{
    /// <summary>Every hole is 1600 wide. Game1.cs:138-147.</summary>
    public const int LevelWidth = 1600;
    /// <summary>Every hole is 480 high. Game1.cs:138-147.</summary>
    public const int LevelHeight = 480;
    /// <summary>The tee, the same for all four holes. Game1.cs:138-147.</summary>
    public static readonly Vector2 Tee = new(44, 431);

    public GolfLevel(Image mask, Vector2 start, int width, int height)
    {
        if (mask.Width != width || mask.Height != height)
            throw new ArgumentException($"Level image is {mask.Width}x{mask.Height}, expected {width}x{height}.", nameof(mask));
        Mask = mask;
        Start = start;
        Width = width;
        Height = height;
    }

    /// <summary>Loads GoodOleGolf/Levels/level{index} with the original tee and size.</summary>
    public static GolfLevel Load(IImages images, int index) =>
        new(images.LoadPixels("GoodOleGolf/Levels/level" + index), Tee, LevelWidth, LevelHeight);

    public Image Mask { get; }
    public int Width { get; }
    public int Height { get; }
    /// <summary>level.startPosition.</summary>
    public Vector2 Start { get; }
    /// <summary>level.numberofshots (level.cs:21).</summary>
    public int NumberOfShots { get; set; }

    /// <summary>levelmask[x, y]. Callers bounds-check first, as the original did.</summary>
    public Colour PixelAt(int x, int y) => Mask.GetPixel(x, y);
}
