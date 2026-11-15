namespace XnaDemos.Demos.DragSim;

/// <summary>
/// Needle maths and screen layout of the drag strip, ported from
/// legacy/CarSim/DragSimFirstTest/DragSimFirstTest/Game1.cs (Draw, Game1.cs:222-353).
/// </summary>
internal static class DragGauges
{
    // CAR BODY AND WHEELS
    /// <summary>The Viper texture is drawn at 1/ViperScale. Game1.cs:48.</summary>
    public const double ViperScale = 1.6;
    /// <summary>The wheel texture is drawn at 1/(WheelScale x ViperScale). Game1.cs:49.</summary>
    public const double WheelScale = 2.7;
    /// <summary>Centre of the Viper body on screen. Game1.cs:51.</summary>
    public const int ViperX = 300;
    /// <summary>Game1.cs:52.</summary>
    public const int ViperY = 400;
    /// <summary>Front wheel position in body texture pixels. Game1.cs:57.</summary>
    public const int FrontWheelX = 777;
    /// <summary>Rear wheel position in body texture pixels. Game1.cs:58.</summary>
    public const int RearWheelX = 225;
    /// <summary>Game1.cs:59.</summary>
    public const int FrontWheelY = 152;
    /// <summary>Game1.cs:60.</summary>
    public const int RearWheelY = 152;

    // ROAD
    /// <summary>Top of both road tiles. Game1.cs:260-261.</summary>
    public const int RoadY = 470;
    /// <summary>Road tile width; also the wrap limit. Game1.cs:66, :232-253, :260-261.</summary>
    public const int RoadWidth = 838;
    /// <summary>Game1.cs:260-261.</summary>
    public const int RoadHeight = 130;

    // SPEEDOMETER
    /// <summary>Speedometer gap from the right edge of the viewport. Game1.cs:271.</summary>
    public const int SpeedoRightOffset = 275;
    /// <summary>Game1.cs:271.</summary>
    public const int SpeedoTop = 62;
    /// <summary>Game1.cs:271.</summary>
    public const double SpeedoScale = 0.80;
    /// <summary>Needle pivot offset and needle size on the speedometer. Game1.cs:275.</summary>
    public const double SpeedoNeedleScale = 0.40;
    /// <summary>Full-scale speed of the speedometer. Game1.cs:273.</summary>
    public const float MaxSpeedoMph = 240.0f;

    // REV COUNTER
    /// <summary>Rev counter gap from the right edge of the viewport. Game1.cs:279.</summary>
    public const int RevRightOffset = 10;
    /// <summary>Game1.cs:279.</summary>
    public const int RevTop = 10;
    /// <summary>Game1.cs:279.</summary>
    public const double RevScale = 0.66;
    /// <summary>Needle pivot offset on the rev counter (half of RevScale). Game1.cs:315.</summary>
    public const double RevNeedlePivotScale = 0.33;
    /// <summary>Needle size on the rev counter. Game1.cs:315.</summary>
    public const double RevNeedleScale = 0.66;

    /// <summary>Needle origin in needle texture pixels (both needles). Game1.cs:275, :315.</summary>
    public const float NeedleOrigin = 21.5f;

    // TEXT
    /// <summary>"RPM : " figure, gap from the right edge. Game1.cs:317.</summary>
    public const int RpmTextRightOffset = 100;
    /// <summary>Game1.cs:317.</summary>
    public const int RpmTextY = 320;
    /// <summary>Red readouts' left edge. Game1.cs:323-344.</summary>
    public const int ReadoutX = 10;
    /// <summary>First red readout line. Game1.cs:323.</summary>
    public const int ReadoutTop = 40;
    /// <summary>Line spacing of the red readouts (40, 60, ... 240). Game1.cs:323-344.</summary>
    public const int ReadoutStep = 20;

    /// <summary>
    /// Speedometer needle angle, radians clockwise, for <paramref name="mph"/>. Game1.cs:273; the
    /// original multiplies XSpeed by 2.2369362920544f inside the formula, the caller passes mph
    /// (DragCar.SpeedMph uses the same factor).
    /// </summary>
    public static float SpeedoNeedleAngle(float mph) =>
        (float)((Math.PI / 3) + ((mph / 240.0f) * ((4.0 * Math.PI) / 3.0)));

    /// <summary>Rev counter needle angle, radians clockwise, for <paramref name="rpm"/>. Game1.cs:311-312.</summary>
    public static float RevNeedleAngle(float rpm)
    {
        if (rpm < 1000) return (((float)(Math.PI / 9.0) / 1000.0f) * rpm);
        return (float)((Math.PI / 9.0) + (((rpm - 1000.0f) / 1000.0f) * (Math.PI / 4.5f)));
    }
}
