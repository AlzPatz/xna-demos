using XnaDemos.Demos.DragSim.Physics;

namespace XnaDemos.Demos.DragSim;

/// <summary>
/// The two road tiles and their wrap (Game1.cs:65-66, :226-256). Each tile ends every
/// <see cref="Advance"/> within [-838, 838].
/// </summary>
internal sealed class RoadScroller
{
    /// <summary>Tile width in screen pixels; also the wrap limit. Game1.cs:66, :232-253.</summary>
    public const float TileWidth = 838.0f;
    /// <summary>Game1.cs:65.</summary>
    public const float Road1Start = 0.0f;
    /// <summary>Game1.cs:66.</summary>
    public const float Road2Start = -838.0f;

    public float Road1X { get; private set; } = Road1Start;
    public float Road2X { get; private set; } = Road2Start;

    /// <summary>
    /// Screen pixels per metre: ((wheel texture width) / (2.7 x 1.6)) / (2 x WheelRadius), so the
    /// drawn wheel's diameter is 2 x WheelRadius metres. Game1.cs:124.
    /// </summary>
    public static float WorldScaler(int wheelTextureWidth) =>
        (float)(((1.0f * wheelTextureWidth) / (1.0f * DragGauges.WheelScale * DragGauges.ViperScale)) / (2.0f * DragCar.WheelRadius));

    /// <summary>
    /// Moves both tiles left by <paramref name="px"/> (Game1.cs:227-228; the caller passes
    /// speed x WorldScaler x dt) and wraps them in the original's order (Game1.cs:229-256). The
    /// original's do/while loops are written as plain while loops (same behaviour).
    /// </summary>
    public void Advance(float px)
    {
        float road1x = Road1X - px; // Game1.cs:227
        float road2x = Road2X - px; // Game1.cs:228

        while (road1x < -838.0f) road1x += (2.0f * 838.0f); // Game1.cs:230-235
        while (road2x < -838.0f) road2x += (2.0f * 838.0f); // Game1.cs:237-242
        while (road1x > 838.0f) road1x -= (2.0f * 838.0f);  // Game1.cs:244-249
        while (road2x > 838.0f) road2x -= (2.0f * 838.0f);  // Game1.cs:251-256

        Road1X = road1x;
        Road2X = road2x;
    }

    /// <summary>Back to the starting offsets (Game1.cs:65-66).</summary>
    public void Reset()
    {
        Road1X = Road1Start;
        Road2X = Road2Start;
    }
}
