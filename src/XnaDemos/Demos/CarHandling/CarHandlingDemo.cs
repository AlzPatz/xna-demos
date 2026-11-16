using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.CarHandling.Model;
using XnaDemos.Framework;

namespace XnaDemos.Demos.CarHandling;

/// <summary>
/// Car Handling (2012): the top-down F1 car of CarPhysicsFarseer on its walled race track, with a
/// follow camera. A port of Game1.cs (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Game1.cs)
/// for one player around <see cref="CarWorld"/> (the Box2D.NET world) and 1/3's <see cref="CarModel"/>.
///
/// Port notes:
/// - Ported: the player HUD (<see cref="CarHud"/>, Game1.cs:687-690), the wheel load circles
///   (Game1.cs:543-556 and the like) and the looped engine sound (<see cref="EngineSound"/>,
///   Game1.cs:215-222, 308-314).
/// - The wheel load circles were always on (b_draw_wheel_load_circles = true, Game1.cs:46) with no
///   key; here F2 toggles them, on by default. The original multiplied the circle scale by f_zoom
///   (Game1.cs:546); the camera transform applies the zoom here, so that factor is dropped.
/// - Not ported: the diagnostics HUD (obj_CarDiagnosticsHUD.cs draws nothing, its body is
///   commented out at lines 32-44, and Game1.cs:691 calls it); the wheel load text (off,
///   b_draw_wheel_load_text = false, Game1.cs:47); the wheel spin dots (Game1.cs:561-570 and the
///   like).
/// - Dropped: the pad Back button quitting (Game1.cs:499); the shell owns exit.
/// - The original's keyboard had no controls (pad only). Keys are added as the ticket lists; the
///   framework has no plus or minus key, so Z zooms in and X zooms out (stand-ins for +/-).
/// - The D-pad pans the focus by 10 px (Game1.cs:476-483), but the camera then follows the car in
///   the same update (Game1.cs:316, 344), so with one player the pan has no lasting effect, as in
///   the original.
/// - The gearbox is the model's default Automatic (Car.cs:25), so E/Q and pad B/A change no gear,
///   as in the original; they still flash the HUD shift light (obj_CarHUD.cs:57-82).
/// </summary>
[Demo("car-handling", "Car Handling", DemoSections.Demos, 60, 2012,
      "Top-down F1 car with tyre physics on a walled race track", 1600, 900, 60,
      Controls = new[]
      {
          "W / Up / right trigger: throttle",
          "S / Down / left trigger: brake",
          "Left Right / A D / left stick: steer",
          "Shift / left stick click / right stick up: clutch",
          "E / pad B: gear up",
          "Q / pad A: gear down",
          "Hold R / pad Start: reverse",
          "Z / pad Y: zoom in",
          "X / pad X: zoom out",
          "F2: wheel load circles",
      },
      HintCorner = ScreenCorner.BottomRight)]
public sealed class CarHandlingDemo : IDemo
{
    /// <summary>Screen size, px. Config.cs:31-32.</summary>
    public const int ScreenWidth = 1600;
    /// <summary>Screen size, px. Config.cs:31-32.</summary>
    public const int ScreenHeight = 900;

    /// <summary>Starting zoom (f_initial_zoom). Config.cs:42.</summary>
    public const float InitialZoom = 1.2f;
    /// <summary>Zoom change per update while pad Y/X is held. Game1.cs:487, 494.</summary>
    public const float ZoomStep = 0.03f;
    /// <summary>Largest zoom. Game1.cs:488.</summary>
    public const float MaxZoom = 5.0f;
    /// <summary>Smallest zoom. Game1.cs:495.</summary>
    public const float MinZoom = 0.5f;
    /// <summary>D-pad pan per update, px. Game1.cs:477-483.</summary>
    public const float PanStep = 10f;

    /// <summary>Background clear colour. Game1.cs:514.</summary>
    public static readonly Colour ClearColour = new(78, 78, 78, 255);
    /// <summary>Player 1's car tint. Game1.cs:398.</summary>
    public static readonly Colour CarColour = new(255, 0, 0, 255);

    /// <summary>BlackWheel source rectangle (0, 0, 33, 19). Game1.cs:560.</summary>
    public static readonly RectangleF WheelSource = new(0, 0, 33, 19);

    /// <summary>circle source rectangle (0, 0, 50, 50). Game1.cs:549.</summary>
    public static readonly RectangleF CircleSource = new(0, 0, 50, 50);
    /// <summary>circle origin (25, 25). Game1.cs:549.</summary>
    public static readonly Vector2 CircleOrigin = new(25, 25);
    /// <summary>Wheel load drawn as a circle of scale 1, N (f_100pc_max_load). Game1.cs:527.</summary>
    public const float FullScaleWheelLoad = 6000.0f;

    internal const Key ZoomInKey = Key.Z;
    internal const Key ZoomOutKey = Key.X;
    /// <summary>Toggles the wheel load circles (the original had no key).</summary>
    internal const Key DiagnosticsKey = Key.F2;

    private ITexture _track = null!;
    private ITexture _car = null!;
    private ITexture _wheel = null!;
    private ITexture _circle = null!;
    private ITexture _hudPanel = null!;
    private ITexture _shiftUp = null!;
    private ITexture _shiftDown = null!;
    private ISound? _sound;

    internal CarHud Hud { get; } = new();
    /// <summary>Wheel load circles on (b_draw_wheel_load_circles = true). Game1.cs:46.</summary>
    internal bool DiagnosticsVisible { get; private set; } = true;

    internal CarWorld? World { get; private set; }
    internal float Zoom { get; private set; } = InitialZoom;
    internal Vector2 Focus { get; private set; }
    internal CarInput LastInput { get; private set; }

    public bool WantsExit => false;

    public void Load(DemoContext ctx)
    {
        // Game1.cs:121, 128, 132
        _track = ctx.Textures.Get("CarPhysicsFarseer/track_texture_texture");
        _car = ctx.Textures.Get("CarPhysicsFarseer/F1_90x240");
        _wheel = ctx.Textures.Get("CarPhysicsFarseer/BlackWheel");
        _hudPanel = ctx.Textures.Get("CarPhysicsFarseer/HUD_flat");     // Game1.cs:126
        _circle = ctx.Textures.Get("CarPhysicsFarseer/circle");         // Game1.cs:135
        _shiftDown = ctx.Textures.Get("CarPhysicsFarseer/Shift_Down");  // Game1.cs:163
        _shiftUp = ctx.Textures.Get("CarPhysicsFarseer/Shift_Up");      // Game1.cs:164

        // Game1.cs:225-229
        var mask = new TrackMask(ctx.Images.LoadPixels("CarPhysicsFarseer/track_texture_flat"));

        // Game1.cs:234: quarter-size polygons, so f_pixelwidth * 4
        string xml = Path.Combine(AppContext.BaseDirectory, "assets", "CarPhysicsFarseer", "track_collision_quarter_size.xml");
        var walls = TrackCollisionXml.Parse(xml, CarModel.MetresPerPixel * TrackCollisionXml.QuarterSizeFactor);

        World?.Dispose();
        World = new CarWorld(walls, mask);
        Zoom = InitialZoom;          // Game1.cs:53
        Focus = World.PositionPixels; // Game1.cs:344
        LastInput = default;
        Hud.Reset();
        DiagnosticsVisible = true;   // Game1.cs:46

        // Game1.cs:215-221: looped, Pitch -1 (ratio 0.5 at the starting 1000 rpm), playing.
        _sound = ctx.Sound;
        _sound.Load(EngineSound.Name, EngineSound.AssetPath, true);
        _sound.SetPitch(EngineSound.Name, EngineSound.PitchRatio(CarModel.EngineRpmStart));
        _sound.Play(EngineSound.Name);
    }

    public void Update(float dt, InputFrame input)
    {
        if (World == null) return;

        if (input.WasPressed(DiagnosticsKey)) DiagnosticsVisible = !DiagnosticsVisible;

        LastInput = ReadInput(input); // Game1.cs:455-471
        Hud.Step(LastInput.ShiftUp, LastInput.ShiftDown); // obj_CarHUD.cs:57-82 (b_JustChangedUp/Down)

        // Game1.cs:476-483
        Vector2 focus = Focus;
        if (input.IsDown(PadButton.DPadLeft)) focus -= Vector2.UnitX * PanStep;
        if (input.IsDown(PadButton.DPadRight)) focus += Vector2.UnitX * PanStep;
        if (input.IsDown(PadButton.DPadUp)) focus -= Vector2.UnitY * PanStep;
        if (input.IsDown(PadButton.DPadDown)) focus += Vector2.UnitY * PanStep;
        Focus = focus;

        // Game1.cs:485-497
        float zoom = Zoom;
        if (input.IsDown(PadButton.Y) || input.IsDown(ZoomInKey))
        {
            zoom += ZoomStep;
            if (zoom > MaxZoom) zoom = MaxZoom;
        }
        if (input.IsDown(PadButton.X) || input.IsDown(ZoomOutKey))
        {
            zoom -= ZoomStep;
            if (zoom < MinZoom) zoom = MinZoom;
        }
        Zoom = zoom;

        World.Step(dt, LastInput); // Game1.cs:301-310

        _sound?.SetPitch(EngineSound.Name, EngineSound.PitchRatio(World.Model.Rpm)); // Game1.cs:311-313

        Focus = World.PositionPixels; // UpdateCameraView, Game1.cs:316, 344
    }

    /// <summary>
    /// Pad mapping of Game1.cs:455-471 with keys added, taking the larger of keyboard and pad:
    /// throttle Up/W or RT; brake Down/S or LT; steer Left/A -1, Right/D +1, else left stick X;
    /// clutch 1 - max(0, right stick up), with left-stick click or Shift as the pedal fully down
    /// (clutch 0); gear edges E or pad B up, Q or pad A down; reverse R or Start held.
    /// </summary>
    internal static CarInput ReadInput(InputFrame input)
    {
        float throttle = MathF.Max(input.IsDown(Key.Up) || input.IsDown(Key.W) ? 1f : 0f, input.RightTrigger); // Game1.cs:455
        float brake = MathF.Max(input.IsDown(Key.Down) || input.IsDown(Key.S) ? 1f : 0f, input.LeftTrigger);    // Game1.cs:456

        float keySteer = 0f;
        if (input.IsDown(Key.Left) || input.IsDown(Key.A)) keySteer -= 1f;
        if (input.IsDown(Key.Right) || input.IsDown(Key.D)) keySteer += 1f;
        float steer = keySteer != 0f ? keySteer : input.LeftStick.X; // Game1.cs:471

        // Game1.cs:457-462. InputFrame sticks are Y down-positive, XNA's are up-positive.
        float pedal = -input.RightStick.Y;
        if (pedal < 0f) pedal = 0f;                                   // Game1.cs:459
        if (input.IsDown(PadButton.LeftStick) || input.IsDown(Key.LeftShift) || input.IsDown(Key.RightShift))
            pedal = 1f;                                               // Game1.cs:460-461
        float clutch = 1f - pedal;                                    // Game1.cs:462

        bool shiftUp = input.WasPressed(Key.E) || input.WasPressed(PadButton.B);   // Game1.cs:463-466
        bool shiftDown = input.WasPressed(Key.Q) || input.WasPressed(PadButton.A); // Game1.cs:467-470
        bool reverse = input.IsDown(Key.R) || input.IsDown(PadButton.Start);       // Game1.cs:458

        return new CarInput(throttle, brake, steer, clutch, shiftUp, shiftDown, reverse);
    }

    /// <summary>
    /// The camera of Game1.cs:519-525 as a transform: world px - focus, times zoom, plus half the
    /// screen.
    /// </summary>
    internal Matrix3x2 CameraTransform() =>
        Matrix3x2.CreateTranslation(-Focus)
        * Matrix3x2.CreateScale(Zoom)
        * Matrix3x2.CreateTranslation(0.5f * ScreenWidth, 0.5f * ScreenHeight); // Game1.cs:60-61

    public void Draw(IDraw2D d)
    {
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), ClearColour); // Game1.cs:514
        if (World == null) return;

        d.Begin(CameraTransform());

        // Track at (0,0), 2048x2048 px. Game1.cs:519-521
        d.Sprite(_track, new RectangleF(0, 0, CarWorld.TrackWidthPx, CarWorld.TrackHeightPx), null, Colour.White);

        BodyState body = World.Body;
        Vector2 carPx = World.PositionPixels;
        float rotation = body.Rotation;

        // Car body, origin at the sprite centre (v2_CAR_CofG_XY = 0.5, Car.cs:52). Game1.cs:530-532
        var carOrigin = new Vector2(0.5f * _car.Width, 0.5f * _car.Height);
        d.Sprite(_car, carPx, new RectangleF(0, 0, _car.Width, _car.Height), CarColour, rotation, carOrigin,
            CarModel.CarTextureScale, SpriteFlip.None, 1f);

        // Wheels: all four use BlackWheel (Game1.cs:560, 597, 632, 667), origin at its centre
        // (Game1.cs:147). Original order RL, RR, FL, FR; the fronts turn by the steering angle
        // (Game1.cs:632, 667).
        var wheelOrigin = new Vector2(0.5f * _wheel.Width, 0.5f * _wheel.Height);
        float steer = World.Model.SteerAngle;
        int[] order = { 2, 3, 0, 1 }; // RL, RR, FL, FR (model order is FL FR RL RR)
        foreach (int w in order)
        {
            Vector2 offset = CarFrame.Rotate(TrackMask.WheelOffsetsTrackPixels[w], rotation); // Game1.cs:538-539
            float wheelRotation = w < 2 ? rotation + steer : rotation;

            // Wheel load circle under the wheel, red for a positive load, blue (mirrored scale) for a
            // negative one. Game1.cs:543-556 (and 581-594, 616-629, 652-665).
            if (DiagnosticsVisible)
            {
                float scale = World.Model.WheelLoad[w] / FullScaleWheelLoad; // Game1.cs:545
                if (scale >= 0.0f)
                    d.Sprite(_circle, carPx + offset, CircleSource, Colour.Red, 0.0f, CircleOrigin, scale, SpriteFlip.None, 1f);
                else
                    d.Sprite(_circle, carPx + offset, CircleSource, Colour.Blue, 0.0f, CircleOrigin, -scale, SpriteFlip.None, 1f);
            }

            d.Sprite(_wheel, carPx + offset, WheelSource, Colour.White, wheelRotation, wheelOrigin,
                CarModel.CarTextureScale, SpriteFlip.None, 1f);
        }

        d.End();

        // Player HUD in screen space. Game1.cs:687-692
        d.Begin(Matrix3x2.Identity);
        Hud.Draw(d, _hudPanel, _shiftUp, _shiftDown, World.Model);
        d.End();
    }

    public void Unload()
    {
        _sound?.Stop(EngineSound.Name); // the original never stops it; the shell needs it stopped on exit
        _sound = null;
        World?.Dispose();
        World = null;
    }
}
