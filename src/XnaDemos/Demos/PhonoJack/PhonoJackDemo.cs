using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// PhonoJack (April 2010, XNA 3.1 on the Ape2D engine), part 1: the level from SimpleLevel.xml
/// drawn from the L1-BG1 tile sheet with per-tile flips, the per-tile pixel collision mask, the 5
/// parallax layers and the drifting blimps, with the camera following a debug cross-hair.
/// Ported from legacy/PhonoJack/Ape2D: screenPlatformer.cs, TiledLevelLayer.cs, ParralaxLayer.cs,
/// BaseBackgroundObject.cs and WorldCollisionCalculator.cs. The player replaces the cross-hair in
/// a later ticket.
///
/// Controls: arrows or WASD move the cross-hair 5 px per step in world space (the original's
/// screen-space cross-hair moved by the DPad, 5 px with RB held, screenPlatformer.cs:333-346);
/// pad Back quits (screenPlatformer.cs:366). Escape is the shell's.
/// </summary>
[Demo("phonojack", "PhonoJack", DemoSections.Demos, 20, 2010,
      "Project Beat platformer engine: a tiled level with pixel-mask collision, five parallax skyline layers and drifting blimps.",
      1280, 720, 60)]
public sealed class PhonoJackDemo : IDemo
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

    private readonly List<PhonoJackBlimp> _blimps = new();
    private Random _random = null!; // ctx.Random, set in Load
    private ITexture _tiles = null!, _background = null!, _blimp = null!, _cursor = null!;
    private int[] _layerOffsetX = Array.Empty<int>();
    private int[] _layerBottom = Array.Empty<int>();

    public PhonoJackLevel Level { get; private set; } = null!;
    public PhonoJackTileMask Mask { get; private set; } = null!;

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

    public bool WantsExit { get; private set; }

    public void Load(DemoContext ctx)
    {
        Level = PhonoJackLevel.LoadOriginal();
        Mask = PhonoJackTileMask.Load(ctx.Images, Level);

        _tiles = ctx.Textures.Get(Level.TileSheetAsset);
        // All five layers use the same sheet (SimpleLevelConfig.xml:43).
        _background = ctx.Textures.Get(Level.Layers[0].Asset);
        _blimp = ctx.Textures.Get(PhonoJackBlimp.Asset);
        _cursor = ctx.Textures.Get(CursorAsset);

        _random = ctx.Random;
        _blimps.Clear();
        _layerOffsetX = new int[Level.Layers.Count];
        _layerBottom = new int[Level.Layers.Count];
        WantsExit = false;

        SetCursor(Level.PlayerStartX, Level.PlayerStartY);
    }

    public void Update(float dt, InputFrame input)
    {
        // XNA's ElapsedGameTime.Milliseconds is whole ms: 16 at a fixed 60 Hz (BaseBackgroundObject.cs:126).
        int frameMs = (int)(dt * 1000f);

        if (input.IsDown(PadButton.Back)) WantsExit = true; // screenPlatformer.cs:366

        float dx = 0, dy = 0;
        if (input.IsDown(Key.Left) || input.IsDown(Key.A)) dx -= CursorStep;
        if (input.IsDown(Key.Right) || input.IsDown(Key.D)) dx += CursorStep;
        if (input.IsDown(Key.Up) || input.IsDown(Key.W)) dy -= CursorStep;
        if (input.IsDown(Key.Down) || input.IsDown(Key.S)) dy += CursorStep;
        SetCursor(CursorX + dx, CursorY + dy);

        // Blimps (screenPlatformer.cs:422-435).
        AddBlimp();
        foreach (var b in _blimps) b.Update(frameMs, CentreX, CentreY, ScreenWidth, ScreenHeight);
        _blimps.RemoveAll(b => !b.IsAlive);
    }

    /// <summary>Puts the cross-hair at a world point (clamped to the world) and moves the camera.</summary>
    internal void SetCursor(float x, float y)
    {
        // Kept inside the world, as the original kept it inside the screen (screenPlatformer.cs:347-350).
        CursorX = Math.Clamp(x, 0f, Level.WorldWidth - 1);
        CursorY = Math.Clamp(y, 0f, Level.WorldHeight - 1);
        UpdateCamera();
    }

    /// <summary>
    /// The screen centre follows the target but stops half a screen from each world edge
    /// (BasePlatformerCharacter.cs:424-431 with TiledLevelLayer.cs:676-696); then the parallax
    /// layers' offsets (ParralaxLayer.cs:205-287).
    /// </summary>
    private void UpdateCamera()
    {
        const int halfW = ScreenWidth / 2, halfH = ScreenHeight / 2;
        CentreX = Math.Clamp(CursorX, halfW, Level.WorldWidth - halfW);
        CentreY = Math.Clamp(CursorY, halfH, Level.WorldHeight - halfH);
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

        // Draw orders: parallax 0, blimps 1, level 2 (screenPlatformer.cs:318, :377, :306).
        d.Begin(Matrix3x2.Identity);
        DrawParallax(d, white);
        DrawBlimps(d, white);
        d.End();

        DrawLevel(d, white);

        // The cross-hair, centred on its point.
        d.Begin(Matrix3x2.Identity);
        d.Sprite(_cursor, new Vector2(CursorX - CameraLeft, CursorY - CameraTop), null, white, 0f,
            new Vector2(_cursor.Width / 2f, _cursor.Height / 2f), 1f, SpriteFlip.None, 0f);
        d.End();
    }

    public void Unload() => _blimps.Clear();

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
