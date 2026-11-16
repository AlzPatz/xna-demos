using System.Drawing;
using System.Globalization;
using System.Numerics;
using XnaDemos.Demos.DragSim.Physics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.DragSim;

/// <summary>
/// Drag Sim (April 2009): the drag strip screen of
/// legacy/CarSim/DragSimFirstTest/DragSimFirstTest/Game1.cs around the <see cref="DragCar"/> physics.
/// A side-on Viper over two independently turning wheels on a scrolling road, a speedometer and a
/// smoothed rev counter, the RPM figure and the original's red drivetrain readouts.
///
/// Port notes:
/// - The original smooths rpm and scrolls the road once per Draw with the frame time; here both run
///   once per fixed 60 Hz Update with dt, so every run gives the same result.
/// - Dropped: the pad Back button quitting (Game1.cs:181-182; the shell owns exit) and the FPS text
///   (Game1.cs:348; the framework has no FPS source).
/// - Text sizes approximate the Kootenay fonts with the built-in font.
/// </summary>
[Demo("drag-sim", "Drag Sim", DemoSections.Demos, 50, 2009,
      "Side-on Viper drag strip with live drivetrain readouts", 800, 600, 60,
      Controls = new[]
      {
          "W / Up / right trigger: throttle",
          "S / Down / left trigger: brake",
          "Space / Shift / left stick up: clutch",
          "C: half clutch",
          "E / A / pad B: gear up",
          "Q / Z / pad A: gear down",
          "B / left shoulder: boost",
          "R: reset",
      },
      HintCorner = ScreenCorner.BottomRight)]
public sealed class DragSimDemo : IDemo
{
    /// <summary>The one on-screen help line (ASCII).</summary>
    internal const string HelpLine =
        "W/Up throttle  S/Down brake  Space/Shift clutch (C half)  E/A gear up  Q/Z gear down  B boost  R reset";

    /// <summary>Line height of the readouts and the RPM figure (approximates Kootenay 10; provisional).</summary>
    internal const float ReadoutTextSize = 14f;

    /// <summary>Help line position: below the rev counter (ends y 274) and above the RPM figure (y 320).</summary>
    internal static readonly Vector2 HelpLinePosition = new(10, 290);

    private ITexture _viper = null!;
    private ITexture _wheel = null!;
    private ITexture _road = null!;
    private ITexture _revs = null!;
    private ITexture _speedo = null!;
    private ITexture _needle = null!;

    private int _viewportWidth;
    private int _viewportHeight;
    private float _worldScaler;

    private readonly RoadScroller _roadScroller = new();
    private readonly RevSmoother _revSmoother = new();

    internal DragCar Car { get; private set; } = new();
    internal RoadScroller Road => _roadScroller;
    /// <summary>The rpm the rev needle shows (RPMTOSHOW, Game1.cs:304).</summary>
    internal float SmoothedRpm => _revSmoother.Value;
    internal DragInput LastInput { get; private set; }
    internal float WorldScaler => _worldScaler;

    public bool WantsExit => false;

    public void Load(DemoContext ctx)
    {
        // Game1.cs:143-149 (Images\Road is road.png in assets/CarSim)
        _viper = ctx.Textures.Get("CarSim/vipercutGreen");
        _wheel = ctx.Textures.Get("CarSim/wheelcutGreen");
        _revs = ctx.Textures.Get("CarSim/RevCounter");
        _needle = ctx.Textures.Get("CarSim/Needle");
        _speedo = ctx.Textures.Get("CarSim/Speedometer");
        _road = ctx.Textures.Get("CarSim/road");

        _viewportWidth = ctx.VirtualSize.Width;
        _viewportHeight = ctx.VirtualSize.Height;

        Car = new DragCar();                                     // Game1.cs:121
        _worldScaler = RoadScroller.WorldScaler(_wheel.Width);    // Game1.cs:124
        _roadScroller.Reset();
        _revSmoother.Clear();
    }

    public void Update(float dt, InputFrame input)
    {
        if (DragControls.ResetPressed(input))
        {
            Car = new DragCar();
            _roadScroller.Reset();
            _revSmoother.Clear();
            LastInput = default;
            return;
        }

        LastInput = DragControls.Read(input);
        Car.Step(dt, LastInput);                                 // Game1.cs:167-169
        _roadScroller.Advance(Car.Speed * _worldScaler * dt);    // Game1.cs:227-228
        _revSmoother.Push(Car.Rpm);                              // Game1.cs:284-305
    }

    public void Draw(IDraw2D d)
    {
        int w = _viewportWidth;

        // Game1.cs:224: clear to black
        d.Rect(new RectangleF(0, 0, _viewportWidth, _viewportHeight), Colour.Black);

        // Road tiles, Game1.cs:260-261
        d.Sprite(_road, new RectangleF((int)_roadScroller.Road1X, DragGauges.RoadY, DragGauges.RoadWidth, DragGauges.RoadHeight), null, Colour.White);
        d.Sprite(_road, new RectangleF((int)_roadScroller.Road2X, DragGauges.RoadY, DragGauges.RoadWidth, DragGauges.RoadHeight), null, Colour.White);

        // Wheels, Game1.cs:266-267: destination rectangle with rotation about the wheel centre.
        double bodyLeft = (1.0 * DragGauges.ViperX) - ((1.0 * _viper.Width / (1.0 * DragGauges.ViperScale)) / 2);
        double bodyTop = (1.0 * DragGauges.ViperY) - (((1.0 * _viper.Height) / (1.0 * DragGauges.ViperScale)) / 2.0);
        int wheelW = (int)((1.0 * _wheel.Width) / (1.0 * DragGauges.WheelScale * DragGauges.ViperScale));
        int wheelH = (int)((1.0 * _wheel.Height) / (1.0 * DragGauges.WheelScale * DragGauges.ViperScale));
        var wheelOrigin = new Vector2((float)(_wheel.Height / 2.0), (float)(_wheel.Height / 2.0));
        var wheelScale = new Vector2(wheelW / (float)_wheel.Width, wheelH / (float)_wheel.Height);
        var front = new Vector2(
            (int)(bodyLeft + (1.0 * DragGauges.FrontWheelX / (1.0 * DragGauges.ViperScale))),
            (int)(bodyTop + (1.0 * DragGauges.FrontWheelY / (1.0 * DragGauges.ViperScale))));
        var rear = new Vector2(
            (int)(bodyLeft + (1.0 * DragGauges.RearWheelX / (1.0 * DragGauges.ViperScale))),
            (int)(bodyTop + (1.0 * DragGauges.RearWheelY / (1.0 * DragGauges.ViperScale))));
        d.Sprite(_wheel, front, null, Colour.White, Car.FrontWheelAngle, wheelOrigin, wheelScale, SpriteFlip.None, 0f);
        d.Sprite(_wheel, rear, null, Colour.White, Car.RearWheelAngle, wheelOrigin, wheelScale, SpriteFlip.None, 0f);

        // Body, Game1.cs:269
        d.Sprite(_viper, new RectangleF(
            (int)(DragGauges.ViperX - ((_viper.Width / DragGauges.ViperScale) / 2)),
            (int)(DragGauges.ViperY - ((_viper.Height / DragGauges.ViperScale) / 2)),
            (int)(_viper.Width / DragGauges.ViperScale),
            (int)(_viper.Height / DragGauges.ViperScale)), null, Colour.White);

        // Speedometer, Game1.cs:271
        d.Sprite(_speedo, new RectangleF(
            (int)(w - DragGauges.SpeedoRightOffset - (DragGauges.SpeedoScale * _speedo.Width)),
            DragGauges.SpeedoTop,
            (int)(DragGauges.SpeedoScale * _speedo.Width),
            (int)(DragGauges.SpeedoScale * _speedo.Height)), null, Colour.White);

        // Speed needle, Game1.cs:273-275
        var needleOrigin = new Vector2(DragGauges.NeedleOrigin, DragGauges.NeedleOrigin);
        var speedoPivot = new Vector2(
            (int)(w - DragGauges.SpeedoRightOffset - (DragGauges.SpeedoNeedleScale * _speedo.Width)),
            (int)(DragGauges.SpeedoTop + (DragGauges.SpeedoNeedleScale * _speedo.Height)));
        d.Sprite(_needle, speedoPivot, null, Colour.White, DragGauges.SpeedoNeedleAngle(Car.SpeedMph),
            needleOrigin, NeedleScale(DragGauges.SpeedoNeedleScale), SpriteFlip.None, 0f);

        // Rev counter, Game1.cs:279
        d.Sprite(_revs, new RectangleF(
            (int)(w - DragGauges.RevRightOffset - (DragGauges.RevScale * _revs.Width)),
            DragGauges.RevTop,
            (int)(DragGauges.RevScale * _revs.Width),
            (int)(DragGauges.RevScale * _revs.Height)), null, Colour.White);

        // Rev needle with the smoothed rpm, Game1.cs:311-315
        var revPivot = new Vector2(
            (int)(w - DragGauges.RevRightOffset - (DragGauges.RevNeedlePivotScale * _revs.Width)),
            (int)(DragGauges.RevTop + (DragGauges.RevNeedlePivotScale * _revs.Height)));
        d.Sprite(_needle, revPivot, null, Colour.White, DragGauges.RevNeedleAngle(SmoothedRpm),
            needleOrigin, NeedleScale(DragGauges.RevNeedleScale), SpriteFlip.None, 0f);

        // RPM figure (raw rpm, as the original), Game1.cs:317
        d.Text("RPM : " + Car.Rpm.ToString("0", CultureInfo.InvariantCulture),
            new Vector2(w - DragGauges.RpmTextRightOffset, DragGauges.RpmTextY), Colour.White, ReadoutTextSize);

        // Red readouts, Game1.cs:321-344
        var lines = ReadoutLines();
        for (int i = 0; i < lines.Count; i++)
        {
            d.Text(lines[i], new Vector2(DragGauges.ReadoutX, DragGauges.ReadoutTop + (i * DragGauges.ReadoutStep)), Colour.Red, ReadoutTextSize);
        }

        d.Text(HelpLine, HelpLinePosition, Colour.White, ReadoutTextSize);
    }

    public void Unload()
    {
    }

    /// <summary>
    /// The eleven red lines with the original's labels and misspellings (Game1.cs:323-344), y 40..240.
    /// </summary>
    internal IReadOnlyList<string> ReadoutLines()
    {
        var inv = CultureInfo.InvariantCulture;
        float? maxTorque = Car.MaxAvailableTorque;
        float? flywheelTorque = Car.TorqueOnFlywheelReadout;
        return new[]
        {
            maxTorque is float mt
                ? "Max Avaliable Torque : " + mt.ToString("0.0", inv) + "Nm"           // Game1.cs:323
                : "Max Avaliable Torque : n/a",                                         // Game1.cs:328
            flywheelTorque is float ft
                ? "Torque On FlyWheel : " + ft.ToString("0.0", inv) + "Nm"             // Game1.cs:324
                : "Torque On FlyWheel : n/a",                                           // Game1.cs:329
            "Torque Through Clutch : " + Car.TorqueThroughClutch.ToString("0.0", inv) + "Nm",          // Game1.cs:332
            "Torque Through Rear Wheels : " + Car.TorqueToRearWheels.ToString("0.0", inv) + "Nm",      // Game1.cs:333
            "FlyWheel Angular Velocity : " + Car.FlywheelAngularVelocity.ToString("0.0", inv) + "Rad/s", // Game1.cs:334
            "Clutch Angular Velocity : " + Car.ClutchAngularVelocity.ToString("0.0", inv) + "Rad/s",   // Game1.cs:335
            "Rear Wheel Rotating Speed : " + Car.RearWheelSpeedMph.ToString("0.0", inv) + "mph",      // Game1.cs:338-339
            "Clutch : " + Car.ClutchReadout.ToString("0.0", inv),                                      // Game1.cs:340
            "Brake : " + Car.BrakeReadout.ToString("0.0", inv),                                        // Game1.cs:341
            "XSpeed : " + Car.SpeedMph.ToString("0.0", inv) + "mph",                                   // Game1.cs:343
            "XAcceleration : " + Car.AccelerationMph.ToString("0.0", inv) + "mph/2",                   // Game1.cs:344
        };
    }

    /// <summary>
    /// Needle scale as the original's destination rectangle: (int)(s x size) / size per axis
    /// (Game1.cs:275, :315).
    /// </summary>
    private Vector2 NeedleScale(double s) => new(
        (int)(s * _needle.Width) / (float)_needle.Width,
        (int)(s * _needle.Height) / (float)_needle.Height);
}
