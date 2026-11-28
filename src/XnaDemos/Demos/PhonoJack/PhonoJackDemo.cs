using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>Which screen the demo shows: the logo (GameDirector.cs:115-116) or the level.</summary>
public enum PhonoJackScreen
{
    Title,
    Level,
}

/// <summary>
/// PhonoJack (April 2010, XNA 3.1 on the Ape2D engine), parts 1-3: the logo title screen, then the
/// level from SimpleLevel.xml drawn from the L1-BG1 tile sheet with per-tile flips, the per-tile
/// pixel collision mask, the 5 parallax layers and the drifting blimps, PhonoJack himself (run,
/// skid, variable jump, wall slide, wall jump) with the camera following him, the three Flamers
/// that walk, turn and shoot harmless fireballs, and the music starting 100 updates into the level.
/// Ported from legacy/PhonoJack: Beat/GameDirector/GameDirector.cs, Ape2D screenSplash.cs (class
/// screenLogo), screenPlatformer.cs, TiledLevelLayer.cs, ParralaxLayer.cs, BaseBackgroundObject.cs,
/// WorldCollisionCalculator.cs, BasePlatformerCharacter.cs, PhonoJackPlatformer.cs,
/// FlamerPlatformer.cs, Projectile.cs and ProjectileLoader.cs.
///
/// The original's front-end text menus (BeatFrontEndScreens, drawn over the logo in a 3D scene)
/// depend on a base class that is not in legacy/, so the title is the logo alone and Enter, a left
/// click or pad Start (the front end's advance button, ScreenSplash.cs:29) starts the level.
///
/// Controls: Enter, click or pad Start on the title starts the level. In the level: arrows / A-D /
/// D-pad / left stick run; Space, Z, Up or pad A / B jump (hold for a higher jump, press beside a
/// green wall to jump off it); Shift, X or pad X runs with the fast acceleration. F1 toggles the debug
/// cross-hair: while it is on, arrows or WASD move it 5 px per step in world space and the camera
/// follows it (the original's screen-space cross-hair moved by the DPad, 5 px with RB held,
/// screenPlatformer.cs:333-346). Pad Back quits (screenSplash.cs:41, screenPlatformer.cs:366).
/// Escape is the shell's (it stops the music). On either screen, keys 1-7 switch on a post-process
/// effect (Textured, Negative, GrayScale, Blurred, MovingWavy, SpotLight, Test distortion; the
/// SpotLight follows the mouse) and 0 turns it off; the original's own bindings are not in legacy/
/// (see <see cref="PhonoJackShaders"/>).
///
/// Part 4 (Ape2D presentation): the effects are GLSL ports of shaderEffect.fx run by the host
/// through <see cref="IPostProcess"/>, and the level opens with the original 3D canvas swing: the
/// host shows the finished frame on the tilted game quad and the camera eases in to the game pose
/// (<see cref="ICanvas3D"/>, <see cref="PhonoJackCanvas3D"/>, <see cref="PhonoJackCanvasCamera"/>;
/// docs/reference/ape2d-canvas/Camera3D.cs:95-131, GameCanvasManager.cs:104-130). Once the camera
/// reaches the game pose the hook turns off and the level is shown flat. The level's own 2D drawing
/// is the same with or without the swing.
/// </summary>
[Demo("phonojack", "PhonoJack", DemoSections.Demos, 10, 2010,
      "Project Beat platformer engine: a tiled level with pixel-mask collision, five parallax skyline layers and drifting blimps.",
      1280, 720, 60,
      Controls = new[]
      {
          "Enter / click / pad Start (title): play",
          "Left Right / A D / D-pad / left stick: run",
          "Space / Z / Up / pad A, B: jump",
          "Shift / X / pad X: run faster",
          "1-7: post-process effect, 0: effect off",
          "Mouse: moves the spotlight effect",
          "F1: free cursor, moved with arrows / W A S D",
          "Pad Back: back to launcher",
      },
      HintCorner = ScreenCorner.BottomRight)]
public sealed class PhonoJackDemo : IDemo, IPostProcess, ICanvas3D
{
    /// <summary>Engine resolution (MANIFEST: 1280x720 screens; TiledLevelLayer.cs:112-113).</summary>
    public const int ScreenWidth = 1280;
    /// <summary>See <see cref="ScreenWidth"/>.</summary>
    public const int ScreenHeight = 720;

    /// <summary>Cross-hair step per update, the original's fast step (screenPlatformer.cs:335-338).</summary>
    public const float CursorStep = 5f;

    /// <summary>1 in this many updates tries a blimp (screenPlatformer.cs:109, :372-373).</summary>
    public const int BlimpTiming = 100;
    /// <summary>screenPlatformer.cs:105.</summary>
    public const int MaxBlimps = 200;

    /// <summary>The red cross-hair, "Content\Random\target" (screenPlatformer.cs:285; MANIFEST Effects table).</summary>
    public const string CursorAsset = "PhonoJack/fx/target";

    /// <summary>"Content/logoscreen", the title (screenSplash.cs:34; MANIFEST screens table).</summary>
    public const string LogoAsset = "PhonoJack/screens/logoscreen";

    /// <summary>
    /// The level music: XACT cue 4 (GameDirector.cs:165, Play(4, "menu", 0, 16)), which MANIFEST.md
    /// maps to menumusic3.wav. Loaded looping. The name is prefixed because the sound manager is
    /// shared by every demo.
    /// </summary>
    public const string MusicName = "phonojack.music";
    /// <summary>See <see cref="MusicName"/>.</summary>
    public const string MusicAsset = "PhonoJack/audio/menumusic3.wav";
    /// <summary>Level updates before the music starts: it plays when the count passes this (GameDirector.cs:30, :161-166).</summary>
    public const int MusicWaitUpdates = 100;

    private readonly List<PhonoJackBlimp> _blimps = new();
    private readonly List<PhonoJackFlamer> _flamers = new();
    private readonly List<PhonoJackProjectile> _projectiles = new();
    private readonly List<PhonoJackProjectile> _projectilesToAdd = new(); // screenPlatformer.cs:51
    private Random _random = null!; // ctx.Random, set in Load
    private ISound _sound = null!;   // ctx.Sound, set in Load
    private int _levelUpdates;
    private bool _musicStarted;
    private ITexture _tiles = null!, _background = null!, _blimp = null!, _cursor = null!;
    private ITexture _logo = null!, _fireball = null!;
    private readonly Dictionary<PhonoJackFlamerSheet, ITexture> _flamerSheets = new();
    private readonly Dictionary<PhonoJackSheet, ITexture> _playerSheets = new();
    private int[] _layerOffsetX = Array.Empty<int>();
    private int[] _layerBottom = Array.Empty<int>();

    public PhonoJackLevel Level { get; private set; } = null!;
    public PhonoJackTileMask Mask { get; private set; } = null!;

    /// <summary>PhonoJack, colliding with <see cref="Mask"/>.</summary>
    public PhonoJackPlayer Player { get; private set; } = null!;

    /// <summary>F1: the debug cross-hair moves and the camera follows it; the player gets no input.</summary>
    public bool DebugCursor { get; internal set; }

    /// <summary>The debug cross-hair in world pixels.</summary>
    public float CursorX { get; private set; }
    public float CursorY { get; private set; }

    /// <summary>World point at the screen centre.</summary>
    public float CentreX { get; private set; }
    public float CentreY { get; private set; }

    /// <summary>World x of the screen's left edge, (int)(centre x - 640) (TiledLevelLayer.cs:213).</summary>
    public int CameraLeft { get; private set; }
    /// <summary>World y of the screen's top edge, (int)(centre y - 360) (TiledLevelLayer.cs:214).</summary>
    public int CameraTop { get; private set; }
    /// <summary>World y of the screen's bottom edge, (int)(centre y + 360) (ParralaxLayer.cs:208).</summary>
    public int CameraBottom { get; private set; }

    /// <summary>Each parallax layer's horizontal scroll in pixels (ParralaxLayer.cs:266).</summary>
    public IReadOnlyList<int> LayerOffsetX => _layerOffsetX;
    /// <summary>Each parallax layer's bottom edge on screen (ParralaxLayer.cs:219).</summary>
    public IReadOnlyList<int> LayerBottomEdge => _layerBottom;

    public IReadOnlyList<PhonoJackBlimp> Blimps => _blimps;

    /// <summary>The Flamers in update order: the stray (300,300) one, then SimpleLevelObjects.xml's.</summary>
    public IReadOnlyList<PhonoJackFlamer> Flamers => _flamers;

    /// <summary>Live fireballs.</summary>
    public IReadOnlyList<PhonoJackProjectile> Projectiles => _projectiles;

    /// <summary>Fireballs fired this step, joining <see cref="Projectiles"/> at the start of the next (screenPlatformer.cs:387-400).</summary>
    public IReadOnlyList<PhonoJackProjectile> PendingProjectiles => _projectilesToAdd;

    /// <summary>Title or level.</summary>
    public PhonoJackScreen Screen { get; private set; }

    /// <summary>Level updates run so far.</summary>
    public int LevelUpdates => _levelUpdates;

    public bool WantsExit { get; private set; }

    private readonly float[] _params = new float[PostProcess.MaxParams];
    private float _elapsedMs;
    private PhonoJackCanvasCamera _canvasCamera = new();
    private static readonly IReadOnlyList<CanvasVertex> GameQuad = PhonoJackCanvas3D.Quad(ScreenWidth, ScreenHeight);

    /// <summary>The selected post-process shader (a <see cref="PhonoJackShaders"/> name), or null for none.</summary>
    public string? ShaderName { get; private set; }

    /// <summary>
    /// Shader inputs, refreshed every step: [ms since Load (the .fx's timer), mouse x / 1280,
    /// mouse y / 720 (the .fx's mousex / mousey, top-down), 0].
    /// </summary>
    public float[] Params => _params;

    /// <summary>The level-start canvas camera, stepped once per level update.</summary>
    public PhonoJackCanvasCamera CanvasCamera => _canvasCamera;

    /// <summary>
    /// On for the whole level: the swing animates, then the camera holds the game pose, as the
    /// original's RenderEngine draws the game canvas as a 3D quad for the whole level
    /// (docs/reference/ape2d-canvas/RenderEngine.cs). Never on the title (its canvas is not ported to 3D).
    /// </summary>
    public bool Canvas3DActive => Screen == PhonoJackScreen.Level;
    public Vector3 CameraPosition => _canvasCamera.Position;
    public Vector3 CameraFocus => _canvasCamera.Focus;
    /// <summary>The game canvas quad at 1280x720 (GameCanvasManager.cs:104-130).</summary>
    public IReadOnlyList<CanvasVertex> CanvasQuad => GameQuad;
    public float FieldOfViewRadians => PhonoJackCanvas3D.ViewAngle;
    public float NearPlane => PhonoJackCanvas3D.NearPlane;
    public float FarPlane => PhonoJackCanvas3D.FarPlane;

    /// <summary>Skips the level-start swing: the camera jumps to the game pose and the 3D hook stays on.</summary>
    internal void FinishSwing() => _canvasCamera.Finish();

    public void Load(DemoContext ctx)
    {
        Level = PhonoJackLevel.LoadOriginal();
        Mask = PhonoJackTileMask.Load(ctx.Images, Level);

        _tiles = ctx.Textures.Get(Level.TileSheetAsset);
        // All five layers use the same sheet (SimpleLevelConfig.xml:43).
        _background = ctx.Textures.Get(Level.Layers[0].Asset);
        _blimp = ctx.Textures.Get(PhonoJackBlimp.Asset);
        _cursor = ctx.Textures.Get(CursorAsset);
        _playerSheets.Clear();
        foreach (var sheet in Enum.GetValues<PhonoJackSheet>())
            _playerSheets[sheet] = ctx.Textures.Get(PhonoJackPlayer.AssetFor(sheet));
        _logo = ctx.Textures.Get(LogoAsset);
        _fireball = ctx.Textures.Get(PhonoJackProjectile.Asset);
        _flamerSheets.Clear();
        foreach (var sheet in Enum.GetValues<PhonoJackFlamerSheet>())
            _flamerSheets[sheet] = ctx.Textures.Get(PhonoJackFlamer.AssetFor(sheet));

        _random = ctx.Random;
        _sound = ctx.Sound;
        _sound.Load(MusicName, MusicAsset, true);
        _levelUpdates = 0;
        _musicStarted = false;
        Screen = PhonoJackScreen.Title; // GameDirector.cs:115-116 pushes the logo screen first
        _blimps.Clear();
        _layerOffsetX = new int[Level.Layers.Count];
        _layerBottom = new int[Level.Layers.Count];
        WantsExit = false;
        DebugCursor = false;
        ShaderName = null;
        _elapsedMs = 0f;
        _canvasCamera = new PhonoJackCanvasCamera();
        Array.Clear(_params);

        Player = new PhonoJackPlayer(Mask.Raw, Level.WorldWidth, Level.WorldHeight, Level.PlayerStartX, Level.PlayerStartY);
        SetCursor(Level.PlayerStartX, Level.PlayerStartY);

        // The stray Flamer (screenPlatformer.cs:296-299), then the level's (screenPlatformer.cs:321, :497-510).
        _flamers.Clear();
        foreach (var (x, y) in PhonoJackLevelObjects.AllFlamerStarts())
            _flamers.Add(new PhonoJackFlamer(Mask.Raw, Level.WorldWidth, Level.WorldHeight, x, y));
        _projectiles.Clear();
        _projectilesToAdd.Clear();
    }

    public void Update(float dt, InputFrame input)
    {
        UpdatePostProcess(dt, input);

        if (Screen == PhonoJackScreen.Title)
        {
            UpdateTitle(input);
            return;
        }

        // XNA's ElapsedGameTime.Milliseconds is whole ms: 16 at a fixed 60 Hz (BaseBackgroundObject.cs:126).
        int frameMs = (int)(dt * 1000f);

        // screenPlatformer.cs:387-420: last step's new fireballs join, dead ones go.
        _projectiles.AddRange(_projectilesToAdd);
        _projectilesToAdd.Clear();
        _projectiles.RemoveAll(p => !p.Alive);

        if (input.IsDown(PadButton.Back)) WantsExit = true; // screenPlatformer.cs:366

        if (input.WasPressed(Key.F1))
        {
            DebugCursor = !DebugCursor;
            if (DebugCursor) SetCursor(Player.WorldX, Player.WorldY); // start the cross-hair on the player
        }

        if (DebugCursor)
        {
            float dx = 0, dy = 0;
            if (input.IsDown(Key.Left) || input.IsDown(Key.A)) dx -= CursorStep;
            if (input.IsDown(Key.Right) || input.IsDown(Key.D)) dx += CursorStep;
            if (input.IsDown(Key.Up) || input.IsDown(Key.W)) dy -= CursorStep;
            if (input.IsDown(Key.Down) || input.IsDown(Key.S)) dy += CursorStep;
            SetCursor(CursorX + dx, CursorY + dy);
            Player.Update(dt, default);
        }
        else
        {
            Player.Update(dt, PhonoJackPlayerInput.From(input));
            // The screen tracks the player (BasePlatformerCharacter.cs:416-431, PhonoJackPlatformer.cs:250).
            UpdateCamera(Player.WorldX, Player.WorldY);
        }

        // Blimps (screenPlatformer.cs:422-435).
        AddBlimp();
        foreach (var b in _blimps) b.Update(frameMs, CentreX, CentreY, ScreenWidth, ScreenHeight);
        _blimps.RemoveAll(b => !b.IsAlive);

        // Flamers after the blimp, so the blimp's roll stays the first Random call of a step.
        foreach (var f in _flamers) f.Update(dt, CameraLeft, CameraTop, _random, _projectilesToAdd);
        foreach (var p in _projectiles) p.Update(dt, CameraLeft, CameraTop);

        // GameDirector.cs:158-166: the music starts once, when the level update count passes 100.
        _levelUpdates++;
        // The canvas camera (Camera3D.cs:98-120); lookatgame is set on the update that pushes the level
        // (GameDirector.cs:152), so it runs from the first level update.
        _canvasCamera.Step(dt);
        if (!_musicStarted && _levelUpdates > MusicWaitUpdates)
        {
            _musicStarted = true;
            _sound.Play(MusicName);
        }
    }

    /// <summary>
    /// Keys 1-7 pick a post-process effect and 0 clears it (on both screens); then the shader
    /// inputs: the .fx's timer (ms) and mouse position in uv.
    /// </summary>
    private void UpdatePostProcess(float dt, InputFrame input)
    {
        foreach (var (key, name) in PhonoJackShaders.ByKey)
            if (input.WasPressed(key)) ShaderName = name;
        if (input.WasPressed(PhonoJackShaders.OffKey)) ShaderName = null;

        _elapsedMs += dt * 1000f;
        _params[0] = _elapsedMs;
        _params[1] = input.MousePosition.X / ScreenWidth;
        _params[2] = input.MousePosition.Y / ScreenHeight;
        _params[3] = 0f;
    }

    /// <summary>
    /// The logo screen (screenSplash.cs:14-50, class screenLogo): pad Back quits (:41); Enter, a
    /// left click or pad Start goes to the level. Nothing else updates, and no Random is drawn.
    /// </summary>
    private void UpdateTitle(InputFrame input)
    {
        if (input.WasPressed(PadButton.Back)) WantsExit = true;
        if (input.WasPressed(Key.Enter) || input.WasPressed(MouseButton.Left) || input.WasPressed(PadButton.Start))
            Screen = PhonoJackScreen.Level;
    }

    /// <summary>Puts the cross-hair at a world point (clamped to the world) and moves the camera.</summary>
    internal void SetCursor(float x, float y)
    {
        // Kept inside the world, as the original kept it inside the screen (screenPlatformer.cs:347-350).
        CursorX = Math.Clamp(x, 0f, Level.WorldWidth - 1);
        CursorY = Math.Clamp(y, 0f, Level.WorldHeight - 1);
        UpdateCamera(CursorX, CursorY);
    }

    /// <summary>
    /// The screen centre follows the target (the player, or the cross-hair while F1 is on) but stops
    /// half a screen from each world edge (BasePlatformerCharacter.cs:424-431 with
    /// TiledLevelLayer.cs:676-696); then the parallax layers' offsets (ParralaxLayer.cs:205-287).
    /// </summary>
    private void UpdateCamera(float targetX, float targetY)
    {
        const int halfW = ScreenWidth / 2, halfH = ScreenHeight / 2;
        CentreX = Math.Clamp(targetX, halfW, Level.WorldWidth - halfW);
        CentreY = Math.Clamp(targetY, halfH, Level.WorldHeight - halfH);
        CameraLeft = (int)(CentreX - halfW);
        CameraTop = (int)(CentreY - halfH);
        CameraBottom = (int)(CentreY + halfH);

        for (int i = 0; i < Level.Layers.Count; i++)
        {
            var layer = Level.Layers[i];
            _layerOffsetX[i] = PhonoJackParallax.OffsetX(layer, CameraLeft);
            _layerBottom[i] = PhonoJackParallax.BottomEdge(layer, Level.WorldHeight, CameraBottom, ScreenHeight);
        }
    }

    /// <summary>screenPlatformer.cs:370-380: always draw the number, spawn on a 1 while under the cap.</summary>
    private void AddBlimp()
    {
        int roll = _random.Next(BlimpTiming);
        if (roll == 1 && _blimps.Count < MaxBlimps)
            _blimps.Add(new PhonoJackBlimp(Level.WorldWidth, Level.WorldHeight, _blimp.Width, _blimp.Height, _random));
    }

    public void Draw(IDraw2D d)
    {
        var white = Colour.White;

        if (Screen == PhonoJackScreen.Title)
        {
            // The logo, full size at (0, 0) (screenSplash.cs:34, Sprite(0, 0, ...)).
            d.Begin(Matrix3x2.Identity);
            d.Sprite(_logo, Vector2.Zero, white);
            d.End();
            return;
        }

        // The level-start swing is the host's 3D canvas (ICanvas3D), so the 2D drawing is plain screen space.
        // Draw orders: parallax 0, blimps 1, level 2 (screenPlatformer.cs:318, :377, :306).
        d.Begin(Matrix3x2.Identity);
        DrawParallax(d, white);
        DrawBlimps(d, white);
        d.End();

        DrawLevel(d, white);

        // Flamers and fireballs, draw order 3 (Flamer.xml:9, screenPlatformer.cs:393).
        d.Begin(Matrix3x2.Identity);
        DrawFlamers(d, white);
        DrawProjectiles(d, white);
        d.End();

        // The player, draw order 4 (PhonoJack.xml:9), after the level.
        d.Begin(Matrix3x2.Identity);
        DrawPlayer(d, white);
        d.End();

        // The cross-hair, centred on its point, only while F1 has it on.
        if (DebugCursor)
        {
            d.Begin(Matrix3x2.Identity);
            d.Sprite(_cursor, new Vector2(CursorX - CameraLeft, CursorY - CameraTop), null, white, 0f,
                new Vector2(_cursor.Width / 2f, _cursor.Height / 2f), 1f, SpriteFlip.None, 0f);
            d.End();
        }
    }

    /// <summary>
    /// PhonoJackPlatformer.cs:306-423: the state's strip and frame at the player's screen point,
    /// origin (WalkingFrameWidth / 2, WalkingFrameHeight / 2) = (52, 67) by int division (:262).
    /// </summary>
    private void DrawPlayer(IDraw2D d, Colour white)
    {
        var p = Player;
        var tex = _playerSheets[p.Sheet];
        d.Sprite(tex, new Vector2(p.WorldX - CameraLeft, p.WorldY - CameraTop),
            new RectangleF(p.Frame * PhonoJackPlayer.FrameWidth, 0, PhonoJackPlayer.FrameWidth, PhonoJackPlayer.FrameHeight),
            white, 0f, new Vector2(PhonoJackPlayer.FrameWidth / 2, PhonoJackPlayer.FrameHeight / 2), 1f,
            p.Flip ? SpriteFlip.FlipHorizontally : SpriteFlip.None, 0f);
    }

    /// <summary>
    /// FlamerPlatformer.cs:218-249: the state's strip and frame at the Flamer's screen point, origin
    /// (37, 57) (:184), mirrored when facing left (:225), only while on screen (:220).
    /// </summary>
    private void DrawFlamers(IDraw2D d, Colour white)
    {
        foreach (var f in _flamers)
        {
            if (!f.OnScreen) continue;
            d.Sprite(_flamerSheets[f.Sheet], new Vector2(f.WorldX - CameraLeft, f.WorldY - CameraTop),
                new RectangleF(f.Frame * PhonoJackFlamer.FrameWidth, 0, PhonoJackFlamer.FrameWidth, PhonoJackFlamer.FrameHeight),
                white, 0f, new Vector2(PhonoJackFlamer.OriginX, PhonoJackFlamer.OriginY), 1f,
                f.FacingLeft ? SpriteFlip.FlipHorizontally : SpriteFlip.None, 0f);
        }
    }

    /// <summary>
    /// Projectile.cs:114-140: the frame at the fireball's screen point, origin (27, 12) (:101), its
    /// rotation, mirrored when heading left (:122), only while on screen (:116).
    /// </summary>
    private void DrawProjectiles(IDraw2D d, Colour white)
    {
        foreach (var p in _projectiles)
        {
            if (!p.OnScreen) continue;
            d.Sprite(_fireball, new Vector2(p.WorldX - CameraLeft, p.WorldY - CameraTop),
                new RectangleF(p.Frame * PhonoJackProjectile.FrameWidth, 0, PhonoJackProjectile.FrameWidth, PhonoJackProjectile.FrameHeight),
                white, p.Rotation, new Vector2(PhonoJackProjectile.OriginX, PhonoJackProjectile.OriginY), 1f,
                p.FacingLeft ? SpriteFlip.FlipHorizontally : SpriteFlip.None, 0f);
        }
    }

    public void Unload()
    {
        _blimps.Clear();
        _flamers.Clear();
        _projectiles.Clear();
        _projectilesToAdd.Clear();
    }

    /// <summary>
    /// ParralaxLayer.cs:299-349: each layer, each grid row, tiles from the left edge across the
    /// screen, cycling the grid columns. Whole tiles are drawn where the original drew the visible
    /// part of each (same pixels on screen).
    /// </summary>
    private void DrawParallax(IDraw2D d, Colour white)
    {
        for (int i = 0; i < Level.Layers.Count; i++)
        {
            var layer = Level.Layers[i];
            int offset = _layerOffsetX[i];
            int firstColumn = PhonoJackParallax.FirstColumn(layer, offset);
            int inTileX = PhonoJackParallax.InTileX(layer, offset);

            for (int row = 0; row < layer.TilesHigh; row++)
            {
                int top = PhonoJackParallax.RowTop(layer, _layerBottom[i], row);
                if (!PhonoJackParallax.RowVisible(layer, top, ScreenHeight)) continue;

                int column = firstColumn;
                for (int x = -inTileX; x < ScreenWidth; x += layer.TileWidth)
                {
                    var src = layer.SourceRect(row, column);
                    d.Sprite(_background, new Vector2(x, top), new RectangleF(src.X, src.Y, src.Width, src.Height),
                        white, 0f, Vector2.Zero, 1f, SpriteFlip.None, 0f);
                    column++;
                    if (column >= layer.TilesWide) column = 0; // :345-346
                }
            }
        }
    }

    /// <summary>BaseBackgroundObject.cs:104-113: current frame, centred, only while on screen.</summary>
    private void DrawBlimps(IDraw2D d, Colour white)
    {
        foreach (var b in _blimps)
        {
            if (!b.Visible) continue;
            d.Sprite(_blimp, new Vector2(b.ScreenX, b.ScreenY),
                new RectangleF(b.Frame * b.FrameWidth, 0, b.FrameWidth, b.FrameHeight), white, 0f,
                new Vector2(PhonoJackBlimp.OriginX * b.FrameWidth, PhonoJackBlimp.OriginY * b.FrameHeight),
                PhonoJackBlimp.Scale, SpriteFlip.None, 0f);
        }
    }

    /// <summary>
    /// TiledLevelLayer.cs:253-651: every tile cell that overlaps the view, in world pixels under the
    /// camera transform, skipping empty cells (:286) and flipping per cell (:284, :665-674).
    /// Only the camera translation applies (the level-start swing is the host's 3D canvas).
    /// </summary>
    private void DrawLevel(IDraw2D d, Colour white)
    {
        int tw = Level.TileWidth, th = Level.TileHeight;
        int firstColumn = Math.Max(0, CameraLeft / tw);
        int lastColumn = Math.Min(Level.TilesWide - 1, (CameraLeft + ScreenWidth - 1) / tw);
        int firstRow = Math.Max(0, CameraTop / th);
        int lastRow = Math.Min(Level.TilesHigh - 1, (CameraTop + ScreenHeight - 1) / th);

        d.Begin(Matrix3x2.CreateTranslation(-CameraLeft, -CameraTop));
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                if (!Level.HasTile(column, row)) continue;
                var src = Level.SheetSourceRect(Level.TileIndex(column, row));
                d.Sprite(_tiles, new Vector2(column * tw, row * th), new RectangleF(src.X, src.Y, src.Width, src.Height),
                    white, 0f, Vector2.Zero, 1f, ToSpriteFlip(Level.FlipCode(column, row)), 0f);
            }
        }
        d.End();
    }

    /// <summary>ReturnSpriteEffects (TiledLevelLayer.cs:665-674): 0 none, 1 horizontal, 2 vertical, anything else both.</summary>
    internal static SpriteFlip ToSpriteFlip(int code) => code switch
    {
        PhonoJackLevel.FlipNone => SpriteFlip.None,
        PhonoJackLevel.FlipHorizontal => SpriteFlip.FlipHorizontally,
        PhonoJackLevel.FlipVertical => SpriteFlip.FlipVertically,
        _ => SpriteFlip.FlipHorizontally | SpriteFlip.FlipVertically,
    };
}
