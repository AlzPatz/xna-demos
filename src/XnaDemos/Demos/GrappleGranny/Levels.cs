using System.Numerics;

namespace XnaDemos.Demos.GrappleGranny;

/// <summary>One level: start position, tool counts and the per-run score (legacy level.cs).</summary>
internal sealed class LevelInfo
{
    public LevelInfo(Vector2 start, int numGrapple, int numGlide, int numParachutes, LevelMask mask)
    {
        Start = start;
        NumGrapple = numGrapple;
        // Legacy level.cs:27-31 never assigns numGlide; it is stored here. Neither copy uses the
        // tool counts (they were never enforced).
        NumGlide = numGlide;
        NumParachutes = numParachutes;
        Mask = mask;
    }

    public Vector2 Start { get; }
    public int NumGrapple { get; }
    public int NumGlide { get; }
    public int NumParachutes { get; }
    public LevelMask Mask { get; }

    public int NumberOfTries = 1;       // legacy level.cs:22
    public float CompletionTime = 0.0f; // legacy level.cs:23
}

internal static class LevelTable
{
    public const int NumberOfLevels = 9; // legacy Game1.cs:58

    /// <summary>Start position and grapple/glide/parachute counts per level (legacy Game1.cs:163-189).</summary>
    public static readonly (Vector2 Start, int Grapple, int Glide, int Parachutes)[] Table =
    {
        (new Vector2(12, 370), 0, 1, 1), // legacy Game1.cs:164
        (new Vector2(12, 370), 1, 1, 1), // legacy Game1.cs:167
        (new Vector2(12, 370), 1, 0, 0), // legacy Game1.cs:170
        (new Vector2(12, 370), 2, 2, 2), // legacy Game1.cs:173
        (new Vector2(12, 370), 2, 2, 2), // legacy Game1.cs:176
        (new Vector2(12, 370), 2, 2, 2), // legacy Game1.cs:179
        (new Vector2(12, 80), 2, 2, 2),  // legacy Game1.cs:182
        (new Vector2(12, 80), 2, 2, 2),  // legacy Game1.cs:185
        (new Vector2(12, 80), 2, 2, 2),  // legacy Game1.cs:188
    };

    /// <summary>Asset path of level i's PNG (the assets folder is lowercase "levels").</summary>
    public static string AssetPath(int i) => "GrappleGranny/levels/level" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
