using System.Drawing;
using System.Globalization;
using System.Numerics;
using XnaDemos.Demos.CarHandling.Model;
using XnaDemos.Framework;

namespace XnaDemos.Demos.CarHandling;

/// <summary>
/// Player 1's dashboard: a port of obj_CarHUD.cs
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/HUD/obj_CarHUD.cs), drawn in
/// screen space. Config.cs:N and Game1.cs:N are in the same legacy folder, Car.cs:N under Car/.
///
/// Port notes:
/// - The shift light is not an rpm light: it flashes Shift_Up or Shift_Down for 10 frames after a
///   gear-button press (obj_CarHUD.cs:15-17, 56-82), whatever the gearbox does with the press.
///   The countdown moved from Draw to <see cref="Step"/> (one call per update); at 60 Hz with one
///   draw per update that is the same 10 lit frames.
/// - The 1x1 colour textures (Game1.cs:184-208) drawn with Color.White are plain filled rects.
/// - The SpriteFont was Arial 10 (CarHud.spritefont); the built-in font is drawn at
///   <see cref="TextSize"/> px instead.
/// </summary>
public sealed class CarHud
{
    /// <summary>HUD top-left, px: (f_boarder, f_boarder) for player 1. Game1.cs:79, 86.</summary>
    public static readonly Vector2 Position = new(20.0f, 20.0f);

    /// <summary>Frames the shift light stays lit (i_NumberFramesForShiftLight). obj_CarHUD.cs:15.</summary>
    public const int ShiftLightFrames = 10;

    /// <summary>Full-scale of the speed bar, mph (i_SPEED_HUD_MaxMPH). Car.cs:39.</summary>
    public const int SpeedHudMaxMph = 220;

    /// <summary>Bar colour opacity (f_car_hud_opacity). Config.cs:54.</summary>
    public const float HudOpacity = 0.7f;

    /// <summary>Rpm fraction below which the bar is yellow. obj_CarHUD.cs:43.</summary>
    public const float OrangeFraction = 0.5f;
    /// <summary>Rpm fraction below which the bar is orange; above it the rpm text is red. obj_CarHUD.cs:35, 45.</summary>
    public const float RedFraction = 0.9f;

    /// <summary>
    /// Line height of the HUD text, px. Provisional: Arial 10 pt (CarHud.spritefont) at 96 dpi is
    /// about 13 px; the built-in font's metrics were not compared.
    /// </summary>
    public const float TextSize = 13f;

    // Bar colours: XNA Color(int, int, int), alpha 255. Config.cs:56-61
    public static readonly Colour HudRed = Colour.FromBytes((int)(HudOpacity * 255), (int)(HudOpacity * 0), (int)(HudOpacity * 0));        // Config.cs:56
    public static readonly Colour HudOrange = Colour.FromBytes((int)(HudOpacity * 255), (int)(HudOpacity * 127), (int)(HudOpacity * 39));  // Config.cs:57
    public static readonly Colour HudYellow = Colour.FromBytes((int)(HudOpacity * 255), (int)(HudOpacity * 255), (int)(HudOpacity * 0));   // Config.cs:58
    public static readonly Colour HudGreen = Colour.FromBytes((int)(HudOpacity * 0), (int)(HudOpacity * 255), (int)(HudOpacity * 0));      // Config.cs:59
    public static readonly Colour HudPurple = Colour.FromBytes((int)(HudOpacity * 32), (int)(HudOpacity * 0), (int)(HudOpacity * 250));    // Config.cs:60
    public static readonly Colour HudLightBlue = Colour.FromBytes((int)(HudOpacity * 5), (int)(HudOpacity * 170), (int)(HudOpacity * 0));  // Config.cs:61

    /// <summary>
    /// XNA Color(0.7f, 0.7f, 0.7f, 0.7f). obj_CarHUD.cs:30, 38, 54, 89. 0.7 * 255 = 178.5, taken
    /// as 179; provisional, XNA's float-to-byte rounding was not checked (178 or 179).
    /// </summary>
    public static readonly Colour TextColour = new(179, 179, 179, 179);
    /// <summary>XNA Color(0.7f, 0, 0, 0.7f), the rpm text above 0.9 of max. obj_CarHUD.cs:36.</summary>
    public static readonly Colour TextRedColour = new(179, 0, 0, 179);

    /// <summary>Rpm bar colour band. obj_CarHUD.cs:43-48.</summary>
    public enum RpmBand
    {
        Yellow,
        Orange,
        Red,
    }

    private int _framesForShiftLight; // i_FramesForShiftLight, obj_CarHUD.cs:16

    /// <summary>True while the shift light shows this update.</summary>
    public bool Lit { get; private set; }
    /// <summary>Which light: Shift_Up (true) or Shift_Down (b_ShiftLightUp). obj_CarHUD.cs:17.</summary>
    public bool Up { get; private set; }

    /// <summary>Rpm as a fraction of max, clamped to 1. obj_CarHUD.cs:41-42.</summary>
    public static float RpmFraction(float rpm)
    {
        float percentage = rpm / CarModel.EngineRpmMax;
        if (percentage > 1.0f) percentage = 1.0f;
        return percentage;
    }

    /// <summary>Rpm bar colour band. obj_CarHUD.cs:41-48.</summary>
    public static RpmBand BandFor(float rpm)
    {
        float percentage = RpmFraction(rpm);
        if (percentage < OrangeFraction) return RpmBand.Yellow;
        if (percentage < RedFraction) return RpmBand.Orange;
        return RpmBand.Red;
    }

    /// <summary>The rpm text is red above 0.9 of max (unclamped). obj_CarHUD.cs:35.</summary>
    public static bool RpmTextRed(float rpm) => rpm / CarModel.EngineRpmMax > RedFraction;

    private static Colour BandColour(RpmBand band) => band switch
    {
        RpmBand.Yellow => HudYellow, // obj_CarHUD.cs:44
        RpmBand.Orange => HudOrange, // obj_CarHUD.cs:46
        _ => HudRed,                 // obj_CarHUD.cs:48
    };

    /// <summary>Clears the shift light (a new HUD).</summary>
    public void Reset()
    {
        _framesForShiftLight = 0;
        Lit = false;
        Up = false;
    }

    /// <summary>
    /// One update of the shift light with this update's gear-button edges. obj_CarHUD.cs:57-82.
    /// </summary>
    public void Step(bool justChangedUp, bool justChangedDown)
    {
        if (justChangedUp)
        {
            _framesForShiftLight = ShiftLightFrames; // obj_CarHUD.cs:59
            Up = true;
        }

        if (justChangedDown)
        {
            _framesForShiftLight = ShiftLightFrames; // obj_CarHUD.cs:65
            Up = false;
        }

        if (_framesForShiftLight > 0)
        {
            _framesForShiftLight--; // obj_CarHUD.cs:71
            Lit = true;
        }
        else
        {
            Lit = false;
        }
    }

    /// <summary>obj_CarHUD.Draw, obj_CarHUD.cs:19-115, in screen space (identity transform).</summary>
    public void Draw(IDraw2D d, ITexture panel, ITexture shiftUp, ITexture shiftDown, CarModel m)
    {
        Vector2 p = Position;
        CultureInfo inv = CultureInfo.InvariantCulture;

        d.Sprite(panel, p, Colour.White); // obj_CarHUD.cs:22

        float percentage;

        // Car # (player 1). obj_CarHUD.cs:30
        d.Text((0 + 1).ToString(inv), p + new Vector2(65, 17), TextColour, TextSize, TextAlign.Left);

        // RPM text. obj_CarHUD.cs:35-38
        d.Text(m.Rpm.ToString("0", inv), p + new Vector2(23, 54),
            RpmTextRed(m.Rpm) ? TextRedColour : TextColour, TextSize, TextAlign.Left);

        // RPM bar. obj_CarHUD.cs:41-49
        percentage = RpmFraction(m.Rpm);
        d.Rect(new RectangleF((int)(p.X + 30), (int)(p.Y + 74 + 30 - (percentage * 30.0f)), 20, (int)(percentage * 30.0f) + 1),
            BandColour(BandFor(m.Rpm)));

        // Gear. obj_CarHUD.cs:54
        d.Text((m.GearIndex + 1).ToString(inv), p + new Vector2(92, 54), TextColour, TextSize, TextAlign.Left);

        // Shift light. obj_CarHUD.cs:69-82
        if (Lit)
            d.Sprite(Up ? shiftUp : shiftDown, new Vector2(p.X + 83, p.Y + 77), Colour.White); // obj_CarHUD.cs:81

        // Speed text. obj_CarHUD.cs:89
        d.Text(m.SpeedMph.ToString("0", inv) + " MPH", p + new Vector2(132, 54), TextColour, TextSize, TextAlign.Left);

        // Speed bar. obj_CarHUD.cs:92-93
        percentage = m.SpeedMph / (1.0f * SpeedHudMaxMph);
        d.Rect(new RectangleF((int)(p.X + 150), (int)(p.Y + 74 + 30 - (percentage * 30.0f)), 20, (int)(percentage * 30.0f) + 1),
            HudPurple);

        // Steer bar. obj_CarHUD.cs:97-101
        percentage = m.Steer;
        if (percentage >= 0.0f)
            d.Rect(new RectangleF((int)(p.X + 57), (int)(p.Y + 144), (int)(percentage * 25.0f), 30), HudLightBlue);
        else
            d.Rect(new RectangleF((int)(p.X + 57) - (int)(-percentage * 25.0f), (int)(p.Y + 144), (int)(-percentage * 25.0f), 30), HudLightBlue);

        // Clutch bar. obj_CarHUD.cs:104-105
        percentage = m.Clutch;
        d.Rect(new RectangleF((int)(p.X + 92), (int)(p.Y + 144 + 30) - (int)(percentage * 30.0f), 20, (int)(percentage * 30.0f)), HudOrange);

        // Brake bar. obj_CarHUD.cs:108-109
        percentage = m.Brake;
        d.Rect(new RectangleF((int)(p.X + 125), (int)(p.Y + 144 + 30) - (int)(percentage * 30.0f), 20, (int)(percentage * 30.0f)), HudRed);

        // Throttle bar. obj_CarHUD.cs:112-113
        percentage = m.Throttle;
        d.Rect(new RectangleF((int)(p.X + 158), (int)(p.Y + 144 + 30) - (int)(percentage * 30.0f), 20, (int)(percentage * 30.0f)), HudGreen);
    }
}
