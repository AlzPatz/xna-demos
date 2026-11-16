using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.GoodOleGolf;

/// <summary>PROGRAMSTATE (GlobalVariables.cs:13).</summary>
public enum GolfProgramState { SplashScreen, Menu, Game, EndGame }

/// <summary>GameState (GlobalVariables.cs:14) less PuttingSwing, which is never reached (see NormalSwing).</summary>
public enum GolfGameState { ViewingLevel, NormalSwing, BallInMotion, WaterHazard, LevelComplete }

/// <summary>
/// Good Ole Golf (WP7, 2011): side-on golf over four 1600x480 holes whose pictures are also the
/// collision mask. Ported from legacy/GoodOleGolf/GoodOleGolf/GoodOleGolf/Game1.cs (flow and
/// drawing), GolfBall.cs (<see cref="GolfBall"/>) and SwingControl.cs (<see cref="NormalSwing"/>).
///
/// Desktop controls replace the touch ones: left-drag pans the hole while viewing; Space or a click
/// tees off (was a two-finger tap); hold the left button for power and drag to aim, release to
/// swing; Enter or a click continues after water, a holed ball or the end screen (was a
/// three-finger tap). Splash and menu take a click as the original took a tap. Escape is the shell's.
///
/// Port additions: the click/drag split while viewing (a left release within
/// <see cref="ClickSlopPx"/> of its press is a click and tees off; a longer drag only pans), and the
/// wind comes from the demo's seeded Random instead of a new Random per hole. Not ported: the FPS
/// readout (Game1.cs:560) and the putting swing (an empty stub that is never reached).
/// </summary>
[Demo("good-ole-golf", "Good Ole Golf", DemoSections.Demos, 40, 2011,
      "Side-on golf over four holes: hold for power, drag to aim, mind the wind, the sand and the water.",
      800, 480, 60)]
public sealed class GoodOleGolfDemo : IDemo
{
    /// <summary>Game1.cs:96.</summary>
    public const int ScreenWidth = 800;
    /// <summary>Game1.cs:97.</summary>
    public const int ScreenHeight = 480;

    /// <summary>
    /// Hole/shots HUD position. The original drew at (0, 0) (Game1.cs:535), where XNA's SpriteFont line
    /// box carried padding above the glyphs; Yak2D's text reaches a few pixels above its position, so
    /// (0, 0) cut the capitals off at the canvas edge. (4, 6) leaves a small margin on both edges
    /// (measured live: glyph tops land on canvas row 3).
    /// </summary>
    public static readonly Vector2 HudPosition = new(4, 6);
    /// <summary>Game1.cs:33.</summary>
    public const int NumberOfLevels = 4;
    /// <summary>ms. Game1.cs:60.</summary>
    public const int SplashScreenTime = 5000;
    /// <summary>Game1.cs:88.</summary>
    public const float GolferScale = 0.8f;

    /// <summary>The PLAY button: 577 &lt; x &lt; 750 and 199 &lt; y &lt; 354, exclusive. Game1.cs:202.</summary>
    public const float PlayLeft = 577, PlayTop = 199, PlayRight = 750, PlayBottom = 354;

    /// <summary>
    /// Port addition: a left release within this many pixels of its press counts as a click (tee
    /// off) rather than a pan drag. Provisional; nothing in the original sets it.
    /// </summary>
    public const float ClickSlopPx = 4f;

    /// <summary>Segoe UI Mono 32 pt Bold, about 43 px (MANIFEST.md).</summary>
    public const float LargeTextSize = 43f;
    /// <summary>Segoe UI Mono 14 pt, about 19 px (MANIFEST.md).</summary>
    public const float SmallTextSize = 19f;

    /// <summary>XNA Color.DarkBlue bytes.</summary>
    public static readonly Colour DarkBlue = new(0, 0, 139, 255);
    /// <summary>XNA Color.WhiteSmoke bytes.</summary>
    public static readonly Colour WhiteSmoke = new(245, 245, 245, 255);

    private ITexture _splash = null!, _menu = null!, _endGame = null!, _ball = null!;
    private ITexture _golferBody = null!, _golferArms = null!, _pixel = null!;
    private readonly ITexture[] _levelTextures = new ITexture[NumberOfLevels];
    private Random _random = new(0);

    private int _splashScreenCount;
    private bool _levelJustStarted;
    private bool _justHitWater;
    private bool _justComplete;

    private Vector2 _golferPosition;
    private bool _isGolferVisible;
    private float _golferHandAngle;

    private Vector2 _lastMouse;
    private Vector2 _viewPressPoint;
    private bool _viewPressValid;

    public GolfLevel[] Levels { get; } = new GolfLevel[NumberOfLevels];
    public GolfProgramState ProgramState { get; private set; } = GolfProgramState.SplashScreen;
    public GolfGameState GameState { get; private set; } = GolfGameState.ViewingLevel;
    public int CurrentLevel { get; private set; }
    public GolfBall? Ball { get; private set; }
    public NormalSwing Swing { get; private set; } = new();
    /// <summary>GlobalVariables.WindAcceleration (X only).</summary>
    public Vector2 Wind { get; private set; }
    public Vector2 ViewFocus { get; private set; }
    public int SplashScreenCount => _splashScreenCount;

    public bool WantsExit => false;

    /// <summary>Sum of every hole's shots (Game1.cs:552-556).</summary>
    public int TotalShots
    {
        get
        {
            int shots = 0;
            for (int i = 0; i < NumberOfLevels; i++) shots += Levels[i].NumberOfShots;
            return shots;
        }
    }

    public void Load(DemoContext ctx)
    {
        _random = ctx.Random;
        for (int i = 0; i < NumberOfLevels; i++)
        {
            Levels[i] = GolfLevel.Load(ctx.Images, i);
            _levelTextures[i] = ctx.Textures.Get("GoodOleGolf/Levels/level" + i);
        }

        _splash = ctx.Textures.Get("GoodOleGolf/splashscreen");
        _menu = ctx.Textures.Get("GoodOleGolf/menuscreen");
        _endGame = ctx.Textures.Get("GoodOleGolf/endgamescreen");
        _ball = ctx.Textures.Get("GoodOleGolf/ball");
        _golferArms = ctx.Textures.Get("GoodOleGolf/golfer_armsandstick");
        _golferBody = ctx.Textures.Get("GoodOleGolf/golfer_body");
        _pixel = ctx.Textures.Get("GoodOleGolf/pixel");

        ProgramState = GolfProgramState.SplashScreen;
        GameState = GolfGameState.ViewingLevel;
        _splashScreenCount = 0;
        CurrentLevel = 0;
        Ball = null;
        Swing = new NormalSwing();
    }

    public void Unload() { }

    /// <summary>Game1.cs:181-422.</summary>
    public void Update(float dt, InputFrame input)
    {
        float dtMs = dt * 1000f;
        Vector2 mouse = input.MousePosition;
        Vector2 mouseMove = mouse - _lastMouse;
        _lastMouse = mouse;

        bool leftPressed = input.WasPressed(MouseButton.Left);
        bool continuePressed = input.WasPressed(Key.Enter) || leftPressed;

        switch (ProgramState)
        {
            case GolfProgramState.SplashScreen:
                // gameTime.ElapsedGameTime.Milliseconds is a whole number (Game1.cs:189).
                _splashScreenCount += (int)dtMs;
                bool cont = leftPressed;
                if (_splashScreenCount > SplashScreenTime) cont = true;
                if (cont)
                {
                    ProgramState = GolfProgramState.Menu;
                    _splashScreenCount = 0;
                }
                break;

            case GolfProgramState.Menu:
                if (leftPressed && mouse.X > PlayLeft && mouse.Y > PlayTop && mouse.X < PlayRight && mouse.Y < PlayBottom)
                {
                    ProgramState = GolfProgramState.Game;
                    CurrentLevel = 0;
                    GameState = GolfGameState.ViewingLevel;
                    _levelJustStarted = true;
                    for (int i = 0; i < NumberOfLevels; i++) Levels[i].NumberOfShots = 0;
                    Swing = new NormalSwing();
                }
                break;

            case GolfProgramState.Game:
                UpdateGame(dt, dtMs, input, mouse, mouseMove, leftPressed, continuePressed);
                break;

            case GolfProgramState.EndGame:
                if (continuePressed) ProgramState = GolfProgramState.SplashScreen;
                break;
        }
    }

    private void UpdateGame(float dt, float dtMs, InputFrame input, Vector2 mouse, Vector2 mouseMove,
                            bool leftPressed, bool continuePressed)
    {
        switch (GameState)
        {
            case GolfGameState.ViewingLevel:
                if (_levelJustStarted) StartHole();

                // Tee off: Space, or a click (release near its press). Port addition, see the class comment.
                bool teeOff = input.WasPressed(Key.Space);
                if (leftPressed)
                {
                    _viewPressPoint = mouse;
                    _viewPressValid = true;
                }
                if (input.WasReleased(MouseButton.Left))
                {
                    if (_viewPressValid && Vector2.Distance(mouse, _viewPressPoint) <= ClickSlopPx) teeOff = true;
                    _viewPressValid = false;
                }

                if (teeOff)
                {
                    GameState = GolfGameState.NormalSwing;
                    Swing.SwingJustStarted = true;
                    _viewPressValid = false;
                }
                else if (input.IsDown(MouseButton.Left) && !leftPressed)
                {
                    // Pan (Game1.cs:257-261) by the move since the last step; a new press has no move yet.
                    var level = Levels[CurrentLevel];
                    var focus = ViewFocus - mouseMove;
                    if (focus.X < 0) focus.X = 0;
                    if (focus.X > level.Width - 1) focus.X = level.Width - 1;
                    if (focus.Y < 0) focus.Y = 0;
                    if (focus.Y > level.Height - 1) focus.Y = level.Height - 1;
                    ViewFocus = focus;
                }
                break;

            case GolfGameState.NormalSwing:
                // Game1.cs:268-299.
                if (Swing.SwingJustStarted)
                {
                    Swing.SwingJustStarted = false;
                    Swing.HasInitialSwingFinished = false;
                    Swing.Reset();
                    _golferHandAngle = 0.0f;
                    Ball!.HitWaterHazard = false;
                    Ball.Velocity = Vector2.Zero;

                    _isGolferVisible = true;
                    _golferPosition = Ball.Position - new Vector2(0, ((_golferBody.Height * GolferScale) / 2.0f) - Ball.Radius);
                }
                else
                {
                    _golferHandAngle = Swing.ArmAngle;
                }

                if (!Swing.HasInitialSwingFinished)
                {
                    Swing.Update(dtMs, leftPressed, input.IsDown(MouseButton.Left), mouse);
                }
                else
                {
                    GameState = GolfGameState.BallInMotion;
                    Ball!.HasComeToRest = false;
                    Ball.Velocity = Swing.BallLaunchVelocity;
                    Levels[CurrentLevel].NumberOfShots++;
                    Swing.Update(dtMs, leftPressed, input.IsDown(MouseButton.Left), mouse);
                }
                break;

            case GolfGameState.BallInMotion:
                // Game1.cs:333-377: flags are checked before the ball moves.
                if (Ball!.ReachedEndOfLevel)
                {
                    GameState = GolfGameState.LevelComplete;
                    _justComplete = true;
                }
                else if (Ball.HitWaterHazard)
                {
                    _justHitWater = true;
                    GameState = GolfGameState.WaterHazard;
                }
                else if (Ball.HasComeToRest)
                {
                    Ball.Velocity = Vector2.Zero;
                    // isongreen is never set (GolfBall.cs:38), so the putting branch is never taken.
                    GameState = GolfGameState.NormalSwing;
                    Swing.BallLaunchVelocity = Vector2.Zero;
                    Swing.SwingJustStarted = true;
                }
                else
                {
                    Ball.Update(dt, Levels[CurrentLevel], Wind);
                }

                if (Swing.StillFinishingSwing)
                {
                    Swing.Update(dtMs, leftPressed, input.IsDown(MouseButton.Left), mouse);
                    _golferHandAngle = Swing.ArmAngle;
                }
                break;

            case GolfGameState.WaterHazard:
                if (_justHitWater) _justHitWater = false;
                if (continuePressed)
                {
                    GameState = GolfGameState.ViewingLevel;
                    _levelJustStarted = true;
                    Levels[CurrentLevel].NumberOfShots++; // Game1.cs:390
                }
                break;

            case GolfGameState.LevelComplete:
                if (_justComplete) _justComplete = false;
                if (continuePressed)
                {
                    GameState = GolfGameState.ViewingLevel;
                    _levelJustStarted = true;
                    CurrentLevel++;
                    if (CurrentLevel == NumberOfLevels) ProgramState = GolfProgramState.EndGame;
                }
                break;
        }

        // The original set this in Draw (Game1.cs:451-454).
        if (ProgramState == GolfProgramState.Game && GameState != GolfGameState.ViewingLevel && Ball != null)
            ViewFocus = Ball.Position;
    }

    /// <summary>Start of a hole (Game1.cs:229-248): new ball on the tee, focus on it, new wind.</summary>
    private void StartHole()
    {
        var level = Levels[CurrentLevel];
        _isGolferVisible = false;
        _levelJustStarted = false;
        _justHitWater = false;
        _justComplete = false;
        _viewPressValid = false;
        Ball = new GolfBall(level.Start.X, level.Start.Y, level.Width, level.Height);
        Ball.ReachedEndOfLevel = false;
        ViewFocus = Ball.Position;
        // Game1.cs:247.
        Wind = new Vector2((float)(_random.NextDouble() - 0.5) * 2.0f * GolfBall.MaxWind, 0.0f);
    }

    // ---- Test hooks ----

    /// <summary>Test hook: enters the game at hole <paramref name="index"/> and starts it.</summary>
    internal void StartLevel(int index)
    {
        ProgramState = GolfProgramState.Game;
        GameState = GolfGameState.ViewingLevel;
        CurrentLevel = index;
        Swing = new NormalSwing();
        StartHole();
    }

    /// <summary>Test hook: the ball at <paramref name="pos"/> at rest, in flight state.</summary>
    internal void PlaceBall(Vector2 pos)
    {
        var level = Levels[CurrentLevel];
        Ball = new GolfBall(pos.X, pos.Y, level.Width, level.Height);
        GameState = GolfGameState.BallInMotion;
    }

    /// <summary>Test hook: the current hole done in <paramref name="shots"/>.</summary>
    internal void ForceHoleComplete(int shots)
    {
        Levels[CurrentLevel].NumberOfShots = shots;
        GameState = GolfGameState.LevelComplete;
        _justComplete = true;
    }

    /// <summary>Test hook: sets the wind.</summary>
    internal void SetWind(Vector2 wind) => Wind = wind;

    // ---- Drawing ----

    public void Draw(IDraw2D d)
    {
        var white = Colour.White;

        d.Begin(Matrix3x2.Identity);
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), Colour.Black);
        switch (ProgramState)
        {
            case GolfProgramState.SplashScreen:
                d.Sprite(_splash, Vector2.Zero, white);
                break;
            case GolfProgramState.Menu:
                d.Sprite(_menu, Vector2.Zero, white);
                break;
            case GolfProgramState.EndGame:
                // Game1.cs:551-557.
                d.Sprite(_endGame, new RectangleF(0, 0, 800, 480), null, white);
                d.Text(TotalShots + " shots for " + NumberOfLevels + " holes", new Vector2(275, 250), white, SmallTextSize);
                break;
        }
        d.End();

        if (ProgramState == GolfProgramState.Game && CurrentLevel < NumberOfLevels) DrawGame(d);
    }

    private void DrawGame(IDraw2D d)
    {
        var white = Colour.White;
        var level = Levels[CurrentLevel];

        // The world, viewed through an 800x480 window centred on the view focus (Game1.cs:484).
        d.Begin(Matrix3x2.CreateTranslation(ScreenWidth / 2f - ViewFocus.X, ScreenHeight / 2f - ViewFocus.Y));
        d.Sprite(_levelTextures[CurrentLevel], new RectangleF(0, 0, level.Width, level.Height), null, white);

        if (_isGolferVisible)
        {
            // Game1.cs:447-448 (integer-division origins, as original).
            d.Sprite(_golferBody, _golferPosition, new RectangleF(0, 0, _golferBody.Width, _golferBody.Height), white, 0.0f,
                new Vector2(_golferBody.Width / 2, _golferBody.Height / 2), GolferScale, SpriteFlip.None, 1.0f);
            d.Sprite(_golferArms,
                _golferPosition + new Vector2(0, ((_golferBody.Height / 2.0f) * GolferScale) - ((_golferArms.Height / 2.0f) * GolferScale)),
                new RectangleF(0, 0, _golferArms.Width, _golferArms.Height), white, _golferHandAngle,
                new Vector2(_golferArms.Width / 2, _golferArms.Height / 2), GolferScale, SpriteFlip.None, 1.0f);
        }

        if (Ball != null)
        {
            // Game1.cs:474.
            d.Sprite(_ball, new RectangleF((int)(Ball.Position.X - (Ball.Width / 2)), (int)(Ball.Position.Y - (Ball.Height / 2)),
                (int)Ball.Width, (int)Ball.Height), new RectangleF(0, 0, _ball.Width, _ball.Height), white);
        }
        d.End();

        // Interface (Game1.cs:510-548).
        d.Begin(Matrix3x2.Identity);

        // Power bar (SwingControl.cs:214-235).
        float? bar = Swing.PowerBarFraction;
        if (bar.HasValue)
            d.Sprite(_pixel, new RectangleF(40, 40, (int)(200.0f * bar.Value), 20), new RectangleF(0, 0, 1, 1), Colour.Red);

        switch (GameState)
        {
            case GolfGameState.ViewingLevel:
                d.Text("View the Level", new Vector2(220, 200), DarkBlue, LargeTextSize);
                d.Text("Drag to look, click or press Space to tee off", new Vector2(180, 260), white, SmallTextSize);
                break;
            case GolfGameState.WaterHazard:
                d.Text("Water Hazard!", new Vector2(200, 200), DarkBlue, LargeTextSize);
                d.Text("Click or press Enter to tee off again", new Vector2(175, 260), white, SmallTextSize);
                break;
            case GolfGameState.LevelComplete:
                d.Text("Hole Complete in " + level.NumberOfShots.ToString("0") + " shots", new Vector2(110, 200), Colour.Red, LargeTextSize);
                d.Text("Click or press Enter to continue", new Vector2(175, 260), white, SmallTextSize);
                break;
        }
        d.Text("Hole :" + (CurrentLevel + 1) + ", Shots :" + level.NumberOfShots.ToString("0"), HudPosition, white, SmallTextSize);

        // Wind bar (Game1.cs:538-546).
        if (Wind.X >= 0.0f)
            d.Sprite(_pixel, new RectangleF(600, 40, (int)(Wind.X * 40.0f), 20), null, Colour.Yellow);
        else
            d.Sprite(_pixel, new RectangleF(600 + (int)(Wind.X * 40.0f), 40, (int)(-Wind.X * 40.0f), 20), null, Colour.Yellow);
        d.Sprite(_pixel, new RectangleF(598, 30, 4, 40), null, WhiteSmoke);

        d.End();
    }
}
