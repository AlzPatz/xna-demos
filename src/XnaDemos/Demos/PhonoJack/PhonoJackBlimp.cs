namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// One background blimp: BaseBackgroundObject.cs as the screen creates it (screenPlatformer.cs:375),
/// a 13-frame Dstrip1 strip drifting left in its own scaled-down "world" above the skyline.
/// Plain data; the demo draws it.
/// </summary>
public sealed class PhonoJackBlimp
{
    /// <summary>screenPlatformer.cs:375 ("Content\BackgroundObjects\Dstrip1", MANIFEST Level table).</summary>
    public const string Asset = "PhonoJack/level/Dstrip1";
    /// <summary>screenPlatformer.cs:375.</summary>
    public const int FrameCount = 13;
    /// <summary>ms between frames. screenPlatformer.cs:375.</summary>
    public const int MsBetweenFrames = 150;
    /// <summary>Origin as a fraction of the frame. screenPlatformer.cs:375.</summary>
    public const float OriginX = 0.5f, OriginY = 0.5f;
    /// <summary>screenPlatformer.cs:375.</summary>
    public const float Scale = 1.0f;
    /// <summary>BaseBackgroundObject.cs:50.</summary>
    public const int MinSpeed = 3;
    /// <summary>BaseBackgroundObject.cs:49 (an exclusive upper bound for Random.Next).</summary>
    public const int MaxSpeed = 20;
    /// <summary>BaseBackgroundObject.cs:51.</summary>
    public const float SpeedScale = 0.01f;
    /// <summary>BaseBackgroundObject.cs:55.</summary>
    public const float VerticalScale = 0.065f;
    /// <summary>BaseBackgroundObject.cs:56.</summary>
    public const float HorizontalScale = 0.35f;
    /// <summary>Extra start distance past the scaled world. BaseBackgroundObject.cs:97.</summary>
    public const int StartPastEdge = 200;
    /// <summary>Extra kill distance past the scaled world. BaseBackgroundObject.cs:141.</summary>
    public const int KillPastEdge = 300;

    private readonly int _worldWidth, _worldHeight;
    private int _msCount;

    /// <summary>
    /// BaseBackgroundObject.cs:86-101: frame size from the strip, start just past the right of the
    /// scaled world, a random height in its top band and a random leftward speed in px/ms.
    /// </summary>
    public PhonoJackBlimp(int worldWidth, int worldHeight, int stripWidth, int stripHeight, Random random)
    {
        _worldWidth = worldWidth;
        _worldHeight = worldHeight;
        FrameWidth = stripWidth / FrameCount;   // :90
        FrameHeight = stripHeight;              // :91
        WorldX = (worldWidth * HorizontalScale) + (FrameWidth / 2) + StartPastEdge;      // :97
        WorldY = random.Next(0, (int)(VerticalScale * worldHeight));                      // :98
        XSpeed = -SpeedScale * random.Next(MinSpeed, MaxSpeed);                          // :99
        YSpeed = 0;                                                                       // :100
    }

    public int FrameWidth { get; }
    public int FrameHeight { get; }
    public float WorldX { get; private set; }
    public float WorldY { get; private set; }
    /// <summary>px per ms, negative (leftward).</summary>
    public float XSpeed { get; }
    public float YSpeed { get; }
    public int Frame { get; private set; }
    public float ScreenX { get; private set; }
    public float ScreenY { get; private set; }
    /// <summary>On screen this update (BaseBackgroundObject.cs:153-154).</summary>
    public bool Visible { get; private set; }
    public bool IsAlive { get; private set; } = true;

    /// <summary>
    /// BaseBackgroundObject.cs:124-144. <paramref name="frameMs"/> is the step's whole milliseconds
    /// (ElapsedGameTime.Milliseconds, :126); the centre is the camera's world centre (screenPlatformer.cs:426-427).
    /// </summary>
    public void Update(int frameMs, float centreX, float centreY, int screenWidth, int screenHeight)
    {
        // :127-133 animation.
        _msCount += frameMs;
        if (_msCount > MsBetweenFrames)
        {
            Frame++;
            _msCount = 0;
            if (Frame >= FrameCount) Frame = 0;
        }

        // :136-137 movement.
        WorldX += XSpeed * frameMs;
        WorldY += YSpeed * frameMs;

        // :146-155 screen position: the blimp layer scrolls at the same scales.
        ScreenX = WorldX - (HorizontalScale * (centreX - (screenWidth / 2)));
        ScreenY = WorldY - (VerticalScale * (centreY - (screenHeight / 2)));
        Visible = !(ScreenX < -FrameWidth || ScreenX > screenWidth + FrameWidth
                    || ScreenY < -FrameHeight || ScreenY > screenHeight + FrameHeight);

        // :141 gone once past either end of its scaled world.
        if (WorldX < -FrameWidth || WorldX > (_worldWidth * HorizontalScale) + FrameWidth + KillPastEdge
            || WorldY < -FrameHeight || WorldY > (_worldHeight * VerticalScale) + FrameHeight)
            IsAlive = false;
    }
}
