using XnaDemos.Framework;

namespace XnaDemos.Demos.GrappleGranny;

/// <summary>What a level pixel means to the physics (legacy Granny.cs:106-135).</summary>
internal enum MaskClass
{
    /// <summary>CLEARSPACE: open air.</summary>
    Clear,
    /// <summary>GREY or BLUE: solid wall.</summary>
    Solid,
    /// <summary>YELLOW: solid and bouncy.</summary>
    Bouncy,
    /// <summary>RED: kills.</summary>
    Kill,
    /// <summary>GREEN: goal zone.</summary>
    Goal,
    /// <summary>Any other colour: not clear (counts as a hit in the sub-step and push-out checks,
    /// legacy Granny.cs:322,424) but has no collision response.</summary>
    Other,
}

/// <summary>
/// A level PNG read as a collision mask, compared with exact colour equality (alpha included), as
/// XNA's Color == in the original. The colours are the original's own, not the framework's named
/// colours (the framework's Green is XNA Color.Green, 0,128,0).
/// </summary>
internal sealed class LevelMask
{
    public static readonly Colour Blue = new(0, 0, 255, 255);          // legacy GlobalVariables.cs:19
    public static readonly Colour Red = new(255, 0, 0, 255);           // legacy GlobalVariables.cs:20
    public static readonly Colour Yellow = new(255, 255, 0, 255);      // legacy GlobalVariables.cs:21
    public static readonly Colour Green = new(0, 255, 0, 255);         // legacy GlobalVariables.cs:22
    public static readonly Colour Grey = new(128, 128, 128, 255);      // legacy GlobalVariables.cs:23
    public static readonly Colour ClearSpace = new(51, 204, 255, 255); // legacy GlobalVariables.cs:24

    public const int ScreenWidth = 800;  // legacy level.cs:34
    public const int ScreenHeight = 480; // legacy level.cs:34

    public LevelMask(Image image)
    {
        Image = image;
    }

    public Image Image { get; }
    public int Width => Image.Width;
    public int Height => Image.Height;

    /// <summary>Off-screen test used throughout the original: x&lt;0, y&lt;0, x&gt;799, y&gt;479 (legacy Granny.cs:97).</summary>
    public static bool IsOffScreen(int x, int y) => x < 0 || y < 0 || x > 799 || y > 479;

    public Colour At(int x, int y) => Image.GetPixel(x, y);

    public bool IsClear(int x, int y) => At(x, y) == ClearSpace;

    public MaskClass Classify(int x, int y) => ClassOf(At(x, y));

    public static MaskClass ClassOf(Colour c)
    {
        if (c == ClearSpace) return MaskClass.Clear;
        if (c == Grey || c == Blue) return MaskClass.Solid;
        if (c == Yellow) return MaskClass.Bouncy;
        if (c == Red) return MaskClass.Kill;
        if (c == Green) return MaskClass.Goal;
        return MaskClass.Other;
    }

    /// <summary>The rope only hooks onto GREY, BLUE or GREEN (legacy GrapplingHook.cs:62-63).</summary>
    public static bool IsGrappleable(Colour c) => c == Grey || c == Blue || c == Green;
}
