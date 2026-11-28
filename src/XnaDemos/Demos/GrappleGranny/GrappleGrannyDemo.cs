using System.Drawing;
using System.Globalization;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.GrappleGranny;

/// <summary>Top-level screens (legacy GlobalVariables.cs:12).</summary>
internal enum ProgramState { Splash, Menu, Game, EndGame }

/// <summary>In-level states (legacy GlobalVariables.cs:13).</summary>
internal enum GameState { Launch, Playing, LevelComplete, Dead }

/// <summary>
/// PLAY = the original's MultiTouch scheme with the fixed camera; NewControls = ButtonToggle touch
/// zones with the follow camera (legacy Game1.cs:251-277).
/// </summary>
internal enum ControlScheme { Play, NewControls }

/// <summary>NEW CONTROLS zone under the single finger (legacy Game1.cs:29-32).</summary>
internal enum ToggleTouchState { None, GrappleArea, FreeFallArea, GlideArea, ParachuteArea }

/// <summary>
/// Grapple Granny (WP7 XNA 4.0, 2011): splash, menu, nine colour-mask levels and an end screen
/// (legacy Game1.cs). Touch is mapped to the desktop:
/// launch = press, drag, release the left mouse; PLAY scheme: hold left mouse = 1 finger (grapple
/// toward the cursor), right mouse or G = 2 fingers (glider), Space or P = 3 fingers (parachute);
/// NEW CONTROLS: the left mouse is the single finger on the original's touch zones.
/// The original's 3-finger "continue" is a left click or Enter.
///
/// Keyboard controls (port addition, alongside the mouse; maths in <see cref="GrannyKeyboard"/>):
/// - Menu: 1 or Enter starts PLAY, 2 starts NEW CONTROLS.
/// - Launch: Left/Right or A/D turn the launch direction (starts 45 degrees up-right), Up/Down or
///   W/S set the pull (0 to MaxLauncherDistance, starts 120), Space or Enter fires. The keys set the
///   launcher exactly as the equivalent mouse drag would.
/// - PLAY: W or Up is the one-finger grapple, aimed 600 px out at 60 degrees above horizontal in
///   the direction Granny is moving (right if still); hold to stay on the rope, release to let go.
///   G and Space/P keep their priority over it.
/// - NEW CONTROLS is a touch-zone scheme and has no keyboard grapple.
/// </summary>
[Demo("grapple-granny", "Grapple Granny", DemoSections.Demos, 20, 2011,
      "Swing, glide and parachute Granny through nine colour-mask levels (WP7 puzzler).", 800, 480, 30,
      Controls = new[]
      {
          "Click (splash): skip",
          "1 / Enter / click PLAY (menu): play, fixed camera",
          "2 / click NEW CONTROLS (menu): touch zones, follow camera",
          "Mouse: drag back from Granny, release to launch",
          "Left Right / A D: turn the launch aim",
          "Up Down / W S: launch pull",
          "Space / Enter: launch",
          "PLAY: hold left mouse: grapple toward the cursor",
          "PLAY: hold W / Up: grapple up and ahead",
          "PLAY: hold right mouse / G: glider",
          "PLAY: hold Space / P: parachute",
          "NEW CONTROLS: left mouse on the touch zones",
          "Click / Enter: continue after a level or a fall",
      },
      HintCorner = ScreenCorner.TopRight)]
public sealed class GrappleGrannyDemo : IDemo
{
    // legacy Game1.cs:125 TargetElapsedTime 333333 ticks = 30 Hz (the attribute's stepHz).

    public const int SplashScreenTime = 5000;          // legacy Game1.cs:88 (ms)
    public const float MaxLauncherDistance = 200.0f;   // legacy Game1.cs:103
    public const float LaunchMultiple = 2.0f;          // legacy Game1.cs:104

    // Menu click regions, strict inequalities as the original.
    public const float MenuButtonLeft = 577f;          // legacy Game1.cs:249,264
    public const float MenuButtonRight = 750f;         // legacy Game1.cs:249,264
    public const float PlayTop = 199f;                 // legacy Game1.cs:249
    public const float PlayBottom = 354f;              // legacy Game1.cs:249
    public const float NewControlsTop = 370f;          // legacy Game1.cs:264
    public const float NewControlsBottom = 450f;       // legacy Game1.cs:264

    // NEW CONTROLS zones.
    public const float FreefallZoneRight = 160f;       // legacy Game1.cs:398
    public const float ChuteGlideZoneLeft = 640f;      // legacy Game1.cs:403,408
    public const float GlideZoneBottom = 240f;         // legacy Game1.cs:404,409

    /// <summary>Built-in font sizes standing in for Font (Segoe UI Mono 14) and FontLarge (32).</summary>
    public const float FontSize = 18f;
    public const float FontLargeSize = 40f;

    /// <summary>Shown on the menu's bottom strip.</summary>
    public const string ControlsLine =
        "Mouse: drag+release launch, hold LMB grapple, RMB/G glider, Space/P parachute, Enter/click continue";

    /// <summary>Shown on the menu's controls strip, above <see cref="ControlsLine"/>.</summary>
    public const string KeysLine =
        "Keys: 1/Enter PLAY, 2 NEW CONTROLS; launch: arrows/WASD aim, Space/Enter fire; W/Up grapple";

    /// <summary>The controls strip shows at full alpha for this long after entering the menu.</summary>
    public const float ControlsStripShowSeconds = 10f;

    /// <summary>Then fades linearly to nothing over this long, uncovering the menu art's small print.</summary>
    public const float ControlsStripFadeSeconds = 1f;

    /// <summary>Touch pads drawn at alpha 0.25 (legacy Game1.cs:74,201).</summary>
    private const float TouchPadAlpha = 0.25f;

    /// <summary>
    /// The original tints the pads (63,63,63,63) under XNA's premultiplied AlphaBlend, which shows the
    /// pad at 25% opacity. The host blends non-premultiplied (SrcAlpha), so the same look needs white
    /// at alpha 63 here; (63,63,63,63) would draw the pads four times darker.
    /// </summary>
    private static readonly Colour TouchOverlayColour = new(255, 255, 255, (byte)(int)(255.0f * TouchPadAlpha));

    /// <summary>XNA Color.DarkRed (the framework has no DarkRed), for the launch crosses (legacy Game1.cs:666-673).</summary>
    private static readonly Colour DarkRed = new(139, 0, 0, 255);

    /// <summary>Outside the level with the follow camera (legacy Game1.cs:628).</summary>
    private static readonly Colour OutsideLevelRed = new(255, 0, 0, 255);

    private ITexture[] _levelTextures = Array.Empty<ITexture>();
    private ITexture? _grannyBall, _ropePiece, _glider, _parachute, _cross;
    private ITexture? _splash, _menu, _endScreen;
    private ITexture? _padFreefall, _padGrapple, _padGlideAndChute;

    private int _splashScreenCount;
    private float _menuSeconds;
    private bool _levelJustStarted;
    private bool _launcherPressed;
    private Vector2 _launcherInitialPosition;
    private Vector2 _launcherEndPosition;
    private Vector2 _launchUnitVector;
    private float _launcherDistance;

    // Keyboard launch (port addition).
    private bool _keyboardLaunchActive;
    private float _keyboardLaunchDeg = GrannyKeyboard.LaunchStartDeg;
    private float _keyboardLaunchDistance = GrannyKeyboard.LaunchStartDistance;
    /// <summary>Space fired the launch and is still held: it is not a parachute until released.</summary>
    private bool _spaceHeldFromLaunch;

    private ToggleTouchState _toggleTouchState = ToggleTouchState.None;
    private GrannyState _beforeChuteState;
    private bool _justToggleTouch;

    internal ProgramState ProgramState { get; private set; } = ProgramState.Splash;
    internal GameState GameState { get; private set; } = GameState.Launch;
    internal ControlScheme Scheme { get; private set; } = ControlScheme.Play;
    internal int CurrentLevel { get; private set; }
    internal LevelInfo[] Levels { get; private set; } = Array.Empty<LevelInfo>();
    internal Granny? Granny { get; private set; }

    internal bool FollowCamera => Scheme == ControlScheme.NewControls;

    // Test hooks: the launcher as the fire code sees it.
    internal Vector2 LauncherInitialPosition => _launcherInitialPosition;
    internal Vector2 LauncherEndPosition => _launcherEndPosition;
    internal Vector2 LaunchUnitVector => _launchUnitVector;
    internal float LauncherDistance => _launcherDistance;
    internal bool KeyboardLaunchActive => _keyboardLaunchActive;
    internal float KeyboardLaunchDeg => _keyboardLaunchDeg;
    internal float KeyboardLaunchDistance => _keyboardLaunchDistance;

    public bool WantsExit => false;

    public void Load(DemoContext ctx)
    {
        _levelTextures = new ITexture[LevelTable.NumberOfLevels];
        Levels = new LevelInfo[LevelTable.NumberOfLevels];
        for (int i = 0; i < LevelTable.NumberOfLevels; i++)
        {
            _levelTextures[i] = ctx.Textures.Get(LevelTable.AssetPath(i));
            var mask = new LevelMask(ctx.Images.LoadPixels(LevelTable.AssetPath(i)));
            var row = LevelTable.Table[i];
            Levels[i] = new LevelInfo(row.Start, row.Grapple, row.Glide, row.Parachutes, mask);
        }

        _splash = ctx.Textures.Get("GrappleGranny/splashscreen");
        _menu = ctx.Textures.Get("GrappleGranny/menuscreen");
        _endScreen = ctx.Textures.Get("GrappleGranny/endgamescreen");
        _grannyBall = ctx.Textures.Get("GrappleGranny/circle");
        _ropePiece = ctx.Textures.Get("GrappleGranny/ropepiece");
        _glider = ctx.Textures.Get("GrappleGranny/glider");
        _parachute = ctx.Textures.Get("GrappleGranny/parachute");
        _cross = ctx.Textures.Get("GrappleGranny/cross");
        _padGrapple = ctx.Textures.Get("GrappleGranny/touch_grapplepad");
        _padFreefall = ctx.Textures.Get("GrappleGranny/touch_freefallpad");
        _padGlideAndChute = ctx.Textures.Get("GrappleGranny/touch_glidandparachutepad");

        ProgramState = ProgramState.Splash;
        GameState = GameState.Launch;
        Scheme = ControlScheme.Play;
        CurrentLevel = 0;
        Granny = null;
        _splashScreenCount = 0;
        _menuSeconds = 0f;
    }

    /// <summary>
    /// Test hook: puts a fresh, still Granny on <paramref name="level"/> at <paramref name="pos"/> in
    /// Freefall and starts playing (no launch).
    /// </summary>
    internal void PlaceGranny(int level, Vector2 pos)
    {
        ProgramState = ProgramState.Game;
        CurrentLevel = level;
        Granny = new Granny(pos.X, pos.Y) { PositionLast = pos, State = GrannyState.Freefall };
        _levelJustStarted = false;
        _launcherPressed = false;
        GameState = GameState.Playing;
    }

    /// <summary>The original's 3-finger touch to restart/continue, as a left click or Enter.</summary>
    private static bool ContinuePressed(InputFrame input) =>
        input.WasPressed(MouseButton.Left) || input.WasPressed(Key.Enter);

    public void Update(float dt, InputFrame input)
    {
        switch (ProgramState)
        {
            case ProgramState.Splash:
            {
                // legacy Game1.cs:236 adds ElapsedGameTime.Milliseconds (whole ms: 33 at 30 Hz).
                _splashScreenCount += (int)(dt * 1000f);
                bool cont = input.WasPressed(MouseButton.Left);
                if (_splashScreenCount > SplashScreenTime) cont = true;
                if (cont)
                {
                    // The only way into the menu: Load, the end screen and the game all pass through the splash.
                    ProgramState = ProgramState.Menu;
                    _splashScreenCount = 0;
                    _menuSeconds = 0f;
                }
                break;
            }
            case ProgramState.Menu:
                _menuSeconds += dt;
                if (input.WasPressed(MouseButton.Left))
                {
                    var m = input.MousePosition;
                    if (m.X > MenuButtonLeft && m.Y > PlayTop && m.X < MenuButtonRight && m.Y < PlayBottom)
                        StartGame(ControlScheme.Play);
                    if (m.X > MenuButtonLeft && m.Y > NewControlsTop && m.X < MenuButtonRight && m.Y < NewControlsBottom)
                        StartGame(ControlScheme.NewControls);
                }
                // Port addition: 1 or Enter is PLAY, 2 is NEW CONTROLS.
                else if (input.WasPressed(Key.D1) || input.WasPressed(Key.Enter))
                    StartGame(ControlScheme.Play);
                else if (input.WasPressed(Key.D2))
                    StartGame(ControlScheme.NewControls);
                break;
            case ProgramState.Game:
                UpdateGame(dt, input);
                break;
            case ProgramState.EndGame:
                if (ContinuePressed(input)) ProgramState = ProgramState.Splash; // legacy Game1.cs:525-528
                break;
        }
    }

    private void StartGame(ControlScheme scheme)
    {
        ProgramState = ProgramState.Game;
        Scheme = scheme;
        CurrentLevel = 0;
        GameState = GameState.Launch;
        _levelJustStarted = true;
        foreach (var level in Levels)
        {
            level.CompletionTime = 0.0f; // legacy Game1.cs:259
            level.NumberOfTries = 0;     // legacy Game1.cs:260
        }
    }

    private void UpdateGame(float dt, InputFrame input)
    {
        switch (GameState)
        {
            case GameState.Launch:
                UpdateLaunch(dt, input);
                break;
            case GameState.Playing:
            {
                var granny = Granny!;
                if (!granny.Alive)
                {
                    GameState = GameState.Dead;
                }
                else if (granny.ReachedEndOfLevel)
                {
                    GameState = GameState.LevelComplete;
                }
                else
                {
                    var level = Levels[CurrentLevel];
                    level.CompletionTime += dt; // legacy Game1.cs:343
                    if (Scheme == ControlScheme.Play) UpdatePlayControls(granny, level, input);
                    else UpdateZoneControls(granny, level, input);
                    granny.Update(dt, level.Mask);
                }
                break;
            }
            case GameState.Dead:
                if (ContinuePressed(input)) // legacy Game1.cs:498-503
                {
                    GameState = GameState.Launch;
                    Levels[CurrentLevel].NumberOfTries++;
                    _levelJustStarted = true;
                }
                break;
            case GameState.LevelComplete:
                if (ContinuePressed(input)) // legacy Game1.cs:510-519
                {
                    GameState = GameState.Launch;
                    _levelJustStarted = true;
                    CurrentLevel++;
                    if (CurrentLevel == LevelTable.NumberOfLevels)
                        ProgramState = ProgramState.EndGame;
                }
                break;
        }
    }

    /// <summary>
    /// Press, drag, release (legacy Game1.cs:284-328); the left mouse is the touch. Port addition:
    /// the keyboard aims and fires too (see the class comment), by setting the launcher exactly as
    /// the equivalent mouse drag would and running the same fire code.
    /// </summary>
    private void UpdateLaunch(float dt, InputFrame input)
    {
        if (_levelJustStarted)
        {
            _levelJustStarted = false;
            _launcherPressed = false;
            var start = Levels[CurrentLevel].Start;
            Granny = new Granny(start.X, start.Y);
            _keyboardLaunchActive = false;
            _keyboardLaunchDeg = GrannyKeyboard.LaunchStartDeg;
            _keyboardLaunchDistance = GrannyKeyboard.LaunchStartDistance;
        }

        if (!_launcherPressed)
        {
            if (input.WasPressed(MouseButton.Left))
            {
                _keyboardLaunchActive = false; // the mouse takes over the launcher
                _launcherInitialPosition = input.MousePosition;
                _launcherEndPosition = input.MousePosition;
                _launchUnitVector = Vector2.Zero;
                _launcherDistance = 0.0f;
                _launcherPressed = true;
            }
            else
            {
                UpdateKeyboardLaunch(dt, input);
            }
        }
        else
        {
            if (!input.IsDown(MouseButton.Left))
            {
                FireLaunch();
            }
            else
            {
                _launcherEndPosition = input.MousePosition;
                // Safeguard (not in the original): XNA normalises a zero vector to NaN, which made a
                // launch without any drag fire Granny with a NaN velocity; here it stays zero (she drops).
                (_launchUnitVector, _launcherDistance) = GrannyKeyboard.DragLaunch(_launcherInitialPosition, _launcherEndPosition);
            }
        }
    }

    /// <summary>Fire Granny with the launcher as it stands (legacy Game1.cs:284-328).</summary>
    private void FireLaunch()
    {
        GameState = GameState.Playing;
        var granny = Granny!;
        granny.State = GrannyState.Freefall;
        float distance = _launcherDistance > MaxLauncherDistance ? MaxLauncherDistance : _launcherDistance;
        granny.Velocity = _launchUnitVector * LaunchMultiple * (distance / Granny.DistanceScaler);
    }

    /// <summary>
    /// Keyboard launch (port addition): Left/Right or A/D turn, Up/Down or W/S pull, Space or Enter
    /// fires. The drag starts at Granny on screen and ends behind her, as a slingshot pull would.
    /// </summary>
    private void UpdateKeyboardLaunch(float dt, InputFrame input)
    {
        int turn = 0;
        if (input.IsDown(Key.Left) || input.IsDown(Key.A)) turn++;
        if (input.IsDown(Key.Right) || input.IsDown(Key.D)) turn--;
        int pull = 0;
        if (input.IsDown(Key.Up) || input.IsDown(Key.W)) pull++;
        if (input.IsDown(Key.Down) || input.IsDown(Key.S)) pull--;
        bool spaceFire = input.WasPressed(Key.Space);
        bool fire = spaceFire || input.WasPressed(Key.Enter);

        if (turn != 0 || pull != 0)
        {
            _keyboardLaunchActive = true;
            _keyboardLaunchDeg = GrannyKeyboard.StepLaunchAngle(_keyboardLaunchDeg, turn, dt);
            _keyboardLaunchDistance = GrannyKeyboard.StepLaunchDistance(_keyboardLaunchDistance, pull, dt, MaxLauncherDistance);
        }
        if (!_keyboardLaunchActive && !fire) return;

        _keyboardLaunchActive = true;
        var granny = Granny!;
        _launcherInitialPosition = FollowCamera ? GrapplingHook.FollowCameraCentre : granny.Position;
        (_launcherEndPosition, _launchUnitVector, _launcherDistance) =
            GrannyKeyboard.KeyboardLaunch(_launcherInitialPosition, _keyboardLaunchDeg, _keyboardLaunchDistance);

        if (fire)
        {
            _keyboardLaunchActive = false;
            _spaceHeldFromLaunch = spaceFire;
            FireLaunch();
        }
    }

    /// <summary>
    /// PLAY (legacy MultiTouch, Game1.cs:347-388). Fingers: 3 if Space or P, else 2 if right mouse
    /// or G, else 1 if left mouse (or, a port addition, W or Up), else 0. A fresh left press is a
    /// fresh 1-finger touch aimed at the cursor; a fresh W/Up press is one aimed by
    /// <see cref="GrannyKeyboard.GrappleTarget"/>.
    /// </summary>
    private void UpdatePlayControls(Granny granny, LevelInfo level, InputFrame input)
    {
        // A Space press that fired the launch is not a parachute until it is let go.
        if (_spaceHeldFromLaunch && !input.IsDown(Key.Space)) _spaceHeldFromLaunch = false;
        bool space = input.IsDown(Key.Space) && !_spaceHeldFromLaunch;
        bool keyGrapple = input.IsDown(Key.W) || input.IsDown(Key.Up);

        int fingers;
        if (space || input.IsDown(Key.P)) fingers = 3;
        else if (input.IsDown(MouseButton.Right) || input.IsDown(Key.G)) fingers = 2;
        else if (input.IsDown(MouseButton.Left) || keyGrapple) fingers = 1;
        else fingers = 0;

        if (fingers > 0)
        {
            if (fingers == 1 && !granny.IsGrappling)
            {
                Vector2? target = null;
                if (input.WasPressed(MouseButton.Left))
                    target = input.MousePosition;
                else if (input.WasPressed(Key.W) || input.WasPressed(Key.Up))
                    target = GrannyKeyboard.GrappleTarget(granny.Position, granny.Velocity.X, FollowCamera);

                if (target.HasValue)
                {
                    granny.State = GrannyState.Grapple;
                    granny.IsGrappling = true;
                    if (!granny.TryStartGrapple(target.Value, level.Mask, FollowCamera))
                    {
                        granny.IsGrappling = false;
                        granny.State = GrannyState.Freefall;
                    }
                }
            }
            if (fingers == 2)
            {
                granny.IsGrappling = false;
                granny.State = GrannyState.Glide;
            }
            if (fingers == 3)
            {
                granny.IsGrappling = false;
                granny.State = GrannyState.Parachute;
            }
        }
        else
        {
            granny.IsGrappling = false;
            granny.State = GrannyState.Freefall;
        }
    }

    /// <summary>NEW CONTROLS (legacy ButtonToggle, Game1.cs:390-487); the left mouse is the finger.</summary>
    private void UpdateZoneControls(Granny granny, LevelInfo level, InputFrame input)
    {
        if (input.IsDown(MouseButton.Left))
        {
            _justToggleTouch = input.WasPressed(MouseButton.Left);

            var m = input.MousePosition;
            if (m.X >= 0 && m.X < FreefallZoneRight && m.Y >= 0 && m.Y < 480)
                _toggleTouchState = ToggleTouchState.FreeFallArea;
            else if (m.X >= ChuteGlideZoneLeft && m.X < 800 && m.Y >= 0 && m.Y < GlideZoneBottom)
                _toggleTouchState = ToggleTouchState.GlideArea;
            else if (m.X >= ChuteGlideZoneLeft && m.X < 800 && m.Y >= GlideZoneBottom && m.Y < 480)
                _toggleTouchState = ToggleTouchState.ParachuteArea;
            else
                _toggleTouchState = ToggleTouchState.GrappleArea;
        }
        else
        {
            _justToggleTouch = _toggleTouchState != ToggleTouchState.None;
            _toggleTouchState = ToggleTouchState.None;
        }

        switch (_toggleTouchState)
        {
            case ToggleTouchState.GrappleArea:
                if (_justToggleTouch)
                {
                    var oldState = granny.State;
                    granny.State = GrannyState.Grapple;
                    granny.IsGrappling = true;
                    if (!granny.TryStartGrapple(input.MousePosition, level.Mask, FollowCamera))
                    {
                        granny.IsGrappling = false;
                        granny.State = oldState;
                    }
                }
                break;
            case ToggleTouchState.GlideArea:
                granny.IsGrappling = false;
                granny.State = GrannyState.Glide;
                break;
            case ToggleTouchState.ParachuteArea:
                if (_justToggleTouch) _beforeChuteState = granny.State;
                granny.IsGrappling = false;
                granny.State = GrannyState.Parachute;
                break;
            case ToggleTouchState.FreeFallArea:
                if (_justToggleTouch)
                {
                    granny.IsGrappling = false;
                    granny.State = GrannyState.Freefall;
                }
                break;
            case ToggleTouchState.None:
                if (_justToggleTouch && granny.State == GrannyState.Parachute)
                {
                    granny.State = _beforeChuteState != GrannyState.Grapple
                        ? _beforeChuteState
                        : GrannyState.Freefall;
                    granny.IsGrappling = false;
                }
                break;
        }
    }

    public void Draw(IDraw2D d)
    {
        var full = new RectangleF(0, 0, 800, 480);
        bool inGame = ProgramState == ProgramState.Game && CurrentLevel < Levels.Length;
        bool follow = inGame && FollowCamera && Granny != null; // legacy Game1.cs:617

        // Background: the render target is cleared black; with the follow camera the screen around
        // the scrolled level shows the red back-buffer clear (legacy Game1.cs:539,628).
        d.Begin(Matrix3x2.Identity);
        d.Rect(full, follow ? OutsideLevelRed : Colour.Black);
        d.End();

        // World pass (legacy Game1.cs:541-615). The follow camera's re-projected quad is a translation.
        var world = follow
            ? Matrix3x2.CreateTranslation(400f - Granny!.Position.X, 240f - Granny.Position.Y)
            : Matrix3x2.Identity;
        d.Begin(world);
        if (inGame)
        {
            d.Sprite(_levelTextures[CurrentLevel], full, null, Colour.White);

            var granny = Granny;
            if (GameState == GameState.Playing && granny != null)
            {
                if (granny.State == GrannyState.Grapple && granny.Grapple != null)
                {
                    var g = granny.Grapple;
                    for (int i = 0; i < g.NumSegments - 1; i++) // all but the end one
                    {
                        var p = g.Segments[i].PositionCurrent;
                        d.Sprite(_ropePiece!, new Vector2(p.X - 2.0f, p.Y - 2.0f), Colour.White);
                    }
                }

                // The original passes a 25x255 source rect on these 25x25 textures; the full 25x25
                // texture is drawn here (the extra rows were the clamped transparent edge).
                switch (granny.State)
                {
                    case GrannyState.Glide:
                    {
                        var flip = granny.Velocity.X >= 0.0f ? SpriteFlip.None : SpriteFlip.FlipHorizontally;
                        d.Sprite(_glider!, granny.Position, null, Colour.White, 0.0f, new Vector2(12.5f, 12.5f), 1.3f, flip, 1.0f); // legacy Game1.cs:574
                        break;
                    }
                    case GrannyState.Parachute:
                    {
                        float angle = 0.0f; // legacy Game1.cs:577-591
                        if (granny.Velocity != Vector2.Zero)
                        {
                            Vector2 vec = Vector2.Normalize(-granny.Velocity);
                            Vector2 up = new Vector2(0, -1);
                            if (vec.X >= 0.0f)
                                angle = (float)Math.Acos((double)Vector2.Dot(up, vec));
                            else
                                angle = (float)((2.0 * Math.PI) - Math.Acos((double)Vector2.Dot(up, vec)));
                        }
                        d.Sprite(_parachute!, granny.Position, null, Colour.White, angle, new Vector2(12.5f, 12.5f), 1.5f, SpriteFlip.None, 1.0f); // legacy Game1.cs:592
                        break;
                    }
                }
            }

            if (granny != null)
            {
                // Drawn 20x20 (legacy Game1.cs:607).
                d.Sprite(_grannyBall!, new RectangleF((int)(granny.Position.X - (Granny.Width / 2)), (int)(granny.Position.Y - (Granny.Height / 2)),
                    (int)Granny.Width, (int)Granny.Height), null, Colour.White);
            }
        }
        d.End();

        // Screen pass (legacy Game1.cs:635-706). The original's FPS readout (:704) is dropped: the
        // framework has no FPS counter.
        d.Begin(Matrix3x2.Identity);
        switch (ProgramState)
        {
            case ProgramState.Splash:
                d.Sprite(_splash!, Vector2.Zero, Colour.White);
                break;
            case ProgramState.Menu:
            {
                d.Sprite(_menu!, Vector2.Zero, Colour.White);
                // Full for ControlsStripShowSeconds, then a linear fade over ControlsStripFadeSeconds.
                float fade = 1f - (_menuSeconds - ControlsStripShowSeconds) / ControlsStripFadeSeconds;
                fade = Math.Clamp(fade, 0f, 1f);
                if (fade > 0f)
                {
                    d.Rect(new RectangleF(0, 434, 800, 22), new Colour(0, 0, 0, (byte)(160 * fade)));
                    d.Text(KeysLine, new Vector2(400, 437), new Colour(255, 255, 255, (byte)(255 * fade)),
                        15f, TextAlign.Centre);
                    d.Rect(new RectangleF(0, 456, 800, 24), new Colour(0, 0, 0, (byte)(160 * fade)));
                    d.Text(ControlsLine, new Vector2(400, 460), new Colour(255, 255, 255, (byte)(255 * fade)),
                        15f, TextAlign.Centre);
                }
                break;
            }
            case ProgramState.Game:
                if (inGame) DrawGameOverlay(d);
                break;
            case ProgramState.EndGame:
            {
                d.Sprite(_endScreen!, full, null, Colour.White);
                float time = 0.0f;
                int tries = 0;
                foreach (var level in Levels)
                {
                    time += level.CompletionTime;
                    tries += level.NumberOfTries;
                }
                d.Text("Total Time : " + time.ToString("0.00", CultureInfo.InvariantCulture) + " seconds",
                    new Vector2(55, 235), Colour.Red, FontLargeSize);
                d.Text(tries.ToString(CultureInfo.InvariantCulture) + " attempts for " +
                       LevelTable.NumberOfLevels.ToString(CultureInfo.InvariantCulture) + " levels",
                    new Vector2(275, 300), Colour.White, FontSize);
                break;
            }
        }
        d.End();
    }

    private void DrawGameOverlay(IDraw2D d)
    {
        if (Scheme == ControlScheme.NewControls)
        {
            d.Sprite(_padFreefall!, new RectangleF(0, 0, 160, 480), null, TouchOverlayColour);       // legacy Game1.cs:649
            d.Sprite(_padGrapple!, new RectangleF(160, 0, 480, 480), null, TouchOverlayColour);      // legacy Game1.cs:650
            d.Sprite(_padGlideAndChute!, new RectangleF(640, 0, 160, 480), null, TouchOverlayColour); // legacy Game1.cs:651
        }

        var level = Levels[CurrentLevel];
        switch (GameState)
        {
            case GameState.Launch:
                if ((_launcherPressed || _keyboardLaunchActive) && Granny != null)
                {
                    float distance = _launcherDistance > MaxLauncherDistance ? MaxLauncherDistance : _launcherDistance;
                    Vector2 ballcross = Granny.Position + (_launchUnitVector * distance);
                    var crossOrigin = new Vector2(22.5f, 22.5f);
                    var crossSource = new RectangleF(0, 0, 45, 45);
                    var at = FollowCamera ? ballcross - Granny.Position + new Vector2(400, 240) : ballcross;
                    d.Sprite(_cross!, at, crossSource, DarkRed, 0.0f, crossOrigin, 0.5f, SpriteFlip.None, 1.0f);
                    d.Sprite(_cross!, _launcherInitialPosition, crossSource, DarkRed, 0.0f, crossOrigin, 1.0f, SpriteFlip.None, 1.0f);
                    d.Sprite(_cross!, _launcherEndPosition, crossSource, DarkRed, 0.0f, crossOrigin, 1.0f, SpriteFlip.None, 1.0f);
                }
                break;
            case GameState.Dead:
                d.Text("Granny is down!", new Vector2(200, 200), Colour.Black, FontLargeSize);
                d.Text("Click or press Enter to restart", new Vector2(175, 260), Colour.Black, FontSize);
                break;
            case GameState.LevelComplete:
                d.Text("Level Complete in " + level.CompletionTime.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    new Vector2(110, 200), Colour.Black, FontLargeSize);
                d.Text("Click or press Enter to continue", new Vector2(175, 260), Colour.Black, FontSize);
                break;
        }

        d.Text("Level :" + (CurrentLevel + 1).ToString(CultureInfo.InvariantCulture) +
               ", Attempt :" + level.NumberOfTries.ToString("0", CultureInfo.InvariantCulture) +
               ", Time :" + level.CompletionTime.ToString("0.00", CultureInfo.InvariantCulture) + "s",
            Vector2.Zero, Colour.Black, FontSize); // legacy Game1.cs:689
    }

    public void Unload() { }
}
