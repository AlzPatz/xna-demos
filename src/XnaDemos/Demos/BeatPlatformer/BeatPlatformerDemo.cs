using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.BeatPlatformer;

/// <summary>
/// Beat Experimental Platformer Engine (BEPE, 2010): the movement test for "Beat". PhonoJack walks
/// and jumps over a 5120x1440 pixel-collision level with a parallax sky and hills, the camera
/// following him and clamping at the level edges. Ported from legacy/BeatPlatformer/.../BEPE.cs
/// (Game1) and Player.cs; physics in <see cref="BeatPlayer"/>, collision in <see cref="LevelMask"/>.
///
/// Controls: Right/D and Left/A walk (Right wins), Space/Up/W or pad A jump, left stick X walks,
/// pad Back quits. The original read only the arrows, Space, pad A, the stick and pad Back
/// (Player.cs:74-108, BEPE.cs:223); Up, W, A and D are this port's additions. Escape is the shell's.
/// Not ported: the FPS readout in the window title (BEPE.cs:337); demos have no title API.
/// </summary>
[Demo("beat-platformer", "BeatPlatformer", DemoSections.Demos, 30, 2010,
      "Beat Experimental Platformer Engine: PhonoJack walks and jumps over pixel-collision hills under a parallax sky.",
      1280, 720, 60,
      Controls = new[]
      {
          "Left Right / A D / left stick: walk",
          "Space / Up / W / pad A: jump",
          "Pad Back: back to launcher",
      },
      HintCorner = ScreenCorner.BottomRight)]
public sealed class BeatPlatformerDemo : IDemo
{
    /// <summary>BEPE.cs:21, :141.</summary>
    public const int ScreenWidth = 1280;
    /// <summary>BEPE.cs:22, :142.</summary>
    public const int ScreenHeight = 720;

    /// <summary>World start position. BEPE.cs:206.</summary>
    public const float PlayerStartX = 150;
    /// <summary>BEPE.cs:207.</summary>
    public const float PlayerStartY = 200;

    /// <summary>Sky scrolls at this fraction of the level. BEPE.cs:93.</summary>
    public const float SkyScrollRate = 0.2f;
    /// <summary>Hills scroll rate. BEPE.cs:94. (The 0.8 middle-distance layer, BEPE.cs:95, is never loaded, BEPE.cs:156.)</summary>
    public const float HillsScrollRate = 0.35f;

    /// <summary>Walk strip frames. BEPE.cs:61.</summary>
    public const int CharCells = 8;
    /// <summary>Cell width the code steps by (the art's frames are 222 wide; the 2 px creep is original). BEPE.cs:62.</summary>
    public const int CharCellWidth = 220;
    /// <summary>Cell height the code asks for (the art is 335 high; see Draw). BEPE.cs:63.</summary>
    public const int CharCellHeight = 355;
    /// <summary>ms between walk frames. BEPE.cs:67.</summary>
    public const float CharTimeBetweenFrames = 70.0f;
    /// <summary>BEPE.cs:105.</summary>
    public const float PlayerScale = 0.5f;
    /// <summary>Origin (220/2, 355-40) = (110, 315). BEPE.cs:292.</summary>
    public static readonly Vector2 CharOrigin = new(CharCellWidth / 2, CharCellHeight - 40);

    /// <summary>Screen position, not world. BEPE.cs:70-71.</summary>
    public static readonly Vector2 DistortionManPosition = new(1000, 50);
    /// <summary>BEPE.cs:73.</summary>
    public const int DistortionFrames = 3;
    /// <summary>ms between frames. BEPE.cs:75.</summary>
    public const float DistortionTimeBetweenFrames = 30.0f;
    /// <summary>Source x step. BEPE.cs:268.</summary>
    public const int DistortionFrameStep = 400;
    /// <summary>Screen position. BEPE.cs:270.</summary>
    public static readonly Vector2 ScratchPosition = new(850, 350);
    /// <summary>Both props are drawn at half size. BEPE.cs:268, :271.</summary>
    public const float PropScale = 0.5f;

    private ITexture _sky = null!, _hills = null!, _level = null!, _char = null!, _distortion = null!, _scratch = null!;
    private int _levelWidth, _levelHeight;

    private int _charFrame;
    private float _charTimer;
    private int _distortionFrame;
    private float _distortionTimer;

    public BeatPlayer Player { get; private set; } = new(PlayerStartX, PlayerStartY);
    public LevelMask Mask { get; private set; } = null!;

    // Screen layout, worked out each update by CalculateLayerAndCharacterScreenPositions.
    public float PlayerScreenX { get; private set; }
    public float PlayerScreenY { get; private set; }
    public int ScreenTopLeftX { get; private set; }
    public int ScreenTopLeftY { get; private set; }
    public int Sky1PositionLeftX { get; private set; }
    public int Sky2PositionLeftX { get; private set; }
    public int SkyTopLeftY { get; private set; }
    public int BackGround1PositionLeftX { get; private set; }
    public int BackGroundTopLeftY { get; private set; }
    public bool TwoBackGroundsNeeded { get; private set; }

    public int CharFrame => _charFrame;
    public int DistortionFrame => _distortionFrame;

    public bool WantsExit { get; private set; }

    public void Load(DemoContext ctx)
    {
        // The collision map is the level picture read back on the CPU (BEPE.cs:168-181).
        Mask = LevelMask.FromImage(ctx.Images.LoadPixels("BeatPlatformer/level"));

        _sky = ctx.Textures.Get("BeatPlatformer/sky");
        _hills = ctx.Textures.Get("BeatPlatformer/hills");
        _level = ctx.Textures.Get("BeatPlatformer/level");
        _char = ctx.Textures.Get("BeatPlatformer/charstrip");
        _distortion = ctx.Textures.Get("BeatPlatformer/distortionman");
        _scratch = ctx.Textures.Get("BeatPlatformer/scratch");

        // The original sets 4 x 2 screens = 5120x1440 (BEPE.cs:200-203), which is level.png's size.
        _levelWidth = Mask.Width;
        _levelHeight = Mask.Height;

        Player = new BeatPlayer(PlayerStartX, PlayerStartY);
        _charFrame = 0;
        _charTimer = 0f;
        _distortionFrame = 0;
        _distortionTimer = 0f;
        WantsExit = false;
        CalculateLayerAndCharacterScreenPositions();
    }

    public void Update(float dt, InputFrame input)
    {
        // The original's per-ms speeds are scaled by the frame time in ms; at a fixed 60 Hz that is
        // dt * 1000 = 16.67 ms (see BeatPlayer's class comment).
        float frameMs = dt * 1000f;

        // Pad Back quit the original (BEPE.cs:223); Escape is handled by the shell.
        if (input.IsDown(PadButton.Back)) WantsExit = true;

        bool right = input.IsDown(Key.Right) || input.IsDown(Key.D);
        bool left = input.IsDown(Key.Left) || input.IsDown(Key.A);
        bool jump = input.IsDown(Key.Space) || input.IsDown(Key.Up) || input.IsDown(Key.W) || input.IsDown(PadButton.A);
        float stickX = input.LeftStick.X;

        Player.Step(frameMs, right, left, jump, stickX, Mask);
        CalculateLayerAndCharacterScreenPositions();

        // Animation timers ran in Draw in the original (BEPE.cs:259-265, :276-283), once per frame;
        // at a fixed 60 Hz, once per update is the same rate.
        _distortionTimer += frameMs;
        if (_distortionTimer > DistortionTimeBetweenFrames)
        {
            _distortionTimer = 0.0f;
            _distortionFrame++;
            if (_distortionFrame >= DistortionFrames) _distortionFrame = 0;
        }

        _charTimer += frameMs;
        if (_charTimer > CharTimeBetweenFrames && Player.Walking)
        {
            _charTimer = 0;
            _charFrame++;
            if (_charFrame >= CharCells) _charFrame = 0;
        }
    }

    public void Draw(IDraw2D d)
    {
        const int W = ScreenWidth, H = ScreenHeight;
        var white = Colour.White; // BEPE.cs:240 onwards

        d.Begin(Matrix3x2.Identity);

        // GraphicsDevice.Clear(Color.Black) (BEPE.cs:235).
        d.Rect(new RectangleF(0, 0, W, H), Colour.Black);

        // Sky, always two pieces (BEPE.cs:240-241).
        d.Sprite(_sky, new RectangleF(Sky1PositionLeftX, 0, W, H), new RectangleF(0, SkyTopLeftY, W, H), white);
        d.Sprite(_sky, new RectangleF(Sky2PositionLeftX, 0, W, H), new RectangleF(0, SkyTopLeftY, W, H), white);

        // Hills, one or two pieces, the original's rectangles literally (BEPE.cs:243-254).
        int bg1X = BackGround1PositionLeftX;
        if (TwoBackGroundsNeeded)
        {
            d.Sprite(_hills, new RectangleF(0, 0, (2 * W) + bg1X, H),
                new RectangleF(-bg1X, BackGroundTopLeftY, (2 * W) + bg1X, H), white);
            d.Sprite(_hills, new RectangleF((2 * W) + bg1X - 1, 0, -W - bg1X, H),
                new RectangleF(0, BackGroundTopLeftY, -W - bg1X, H), white);
        }
        else
        {
            d.Sprite(_hills, new RectangleF(0, 0, W, H), new RectangleF(-bg1X, BackGroundTopLeftY, W, H), white);
        }

        // Level (BEPE.cs:256).
        d.Sprite(_level, new RectangleF(0, 0, W, H), new RectangleF(ScreenTopLeftX, ScreenTopLeftY, W, H), white);

        // Props at fixed screen positions (BEPE.cs:267-271).
        d.Sprite(_distortion, DistortionManPosition,
            new RectangleF(_distortionFrame * DistortionFrameStep, 0, _distortion.Width / 3, _distortion.Height),
            white, 0f, Vector2.Zero, PropScale, SpriteFlip.None, 0f);
        d.Sprite(_scratch, ScratchPosition, new RectangleF(0, 0, _scratch.Width, _scratch.Height),
            white, 0f, Vector2.Zero, PropScale, SpriteFlip.None, 0f);

        // PhonoJack (BEPE.cs:286-321). The original asks for 355 rows of a 335-high strip; the extra
        // rows are outside the image, so the source height is clamped to the texture. The origin
        // stays (110, 315), so his feet land where they did.
        int srcH = Math.Min(CharCellHeight, _char.Height);
        d.Sprite(_char, new Vector2((int)PlayerScreenX, (int)PlayerScreenY),
            new RectangleF(_charFrame * CharCellWidth, 0, CharCellWidth, srcH),
            white, 0f, CharOrigin, PlayerScale,
            Player.FacingLeft ? SpriteFlip.FlipHorizontally : SpriteFlip.None, 0f);

        d.End();
    }

    public void Unload() { }

    /// <summary>A literal port of BEPE.cs:352-449.</summary>
    private void CalculateLayerAndCharacterScreenPositions()
    {
        float px = Player.X, py = Player.Y;

        // Sky: scrolls at SkyScrollRate and wraps every screen width.
        int sky1X = (int)((-px) * SkyScrollRate);
        int temp = (int)((px * SkyScrollRate) / (1.0f * ScreenWidth));
        sky1X += temp * ScreenWidth;

        // Hills: same idea, but the image is two screens wide.
        int bg1X = (int)((-px * HillsScrollRate));
        temp = (int)((px * HillsScrollRate) / (2.0f * ScreenWidth));
        bg1X += temp * 2 * ScreenWidth;

        float screenX, screenY;
        int topLeftX, topLeftY, skyTopY, bgTopY;

        if (px < ((1.0f * ScreenWidth) / 2.0f))
        {
            // Near the start: stop scrolling.
            screenX = px;
            topLeftX = 0;
            sky1X = (int)((-((1.0f * ScreenWidth) / 2.0f)) * SkyScrollRate);
            bg1X = (int)((-((1.0f * ScreenWidth) / 2.0f)) * HillsScrollRate);
        }
        else if (px > (1.0f * _levelWidth - (((1.0f * ScreenWidth) / 2.0f))))
        {
            // Near the end: stop scrolling, layers as if he stood half a screen from the end.
            screenX = ScreenWidth - ((1.0f * _levelWidth) - px);
            topLeftX = _levelWidth - ScreenWidth;

            sky1X = (int)((-(1.0f * _levelWidth - ((1.0f * ScreenWidth) / 2.0f))) * SkyScrollRate);
            temp = (int)(((1.0f * _levelWidth - ((1.0f * ScreenWidth) / 2.0f)) * SkyScrollRate) / (1.0f * ScreenWidth));
            sky1X += temp * ScreenWidth;

            bg1X = (int)((-(1.0f * _levelWidth - ((1.0f * ScreenWidth) / 2.0f))) * HillsScrollRate);
            temp = (int)(((1.0f * _levelWidth - ((1.0f * ScreenWidth) / 2.0f)) * HillsScrollRate) / (2.0f * ScreenWidth));
            bg1X += temp * 2 * ScreenWidth;
        }
        else
        {
            // Centred.
            screenX = (1.0f * ScreenWidth / 2.0f);
            topLeftX = (int)(px - ((1.0f * ScreenWidth) / 2.0f));
        }

        // Y: the same, but nothing wraps (all layers are two screens high).
        if (py < ((1.0f * ScreenHeight) / 2.0f))
        {
            screenY = py;
            topLeftY = 0;
            skyTopY = 0;
            bgTopY = 0;
        }
        else if (py > (1.0f * _levelHeight - ((1.0f * ScreenHeight) / 2.0f)))
        {
            screenY = ScreenHeight - ((1.0f * _levelHeight) - py);
            topLeftY = _levelHeight - ScreenHeight;
            skyTopY = (int)(1.0f * topLeftY * SkyScrollRate);
            bgTopY = (int)(1.0f * topLeftY * HillsScrollRate);
        }
        else
        {
            screenY = (1.0f * ScreenHeight / 2.0f);
            topLeftY = (int)(py - ((1.0f * ScreenHeight) / 2.0f));
            skyTopY = (int)(1.0f * topLeftY * SkyScrollRate);
            bgTopY = (int)(1.0f * topLeftY * HillsScrollRate);
        }

        PlayerScreenX = screenX;
        PlayerScreenY = screenY;
        ScreenTopLeftX = topLeftX;
        ScreenTopLeftY = topLeftY;
        Sky1PositionLeftX = sky1X;
        // The second sky piece is always a screen width to the right (BEPE.cs:438).
        Sky2PositionLeftX = sky1X + ScreenWidth;
        SkyTopLeftY = skyTopY;
        BackGround1PositionLeftX = bg1X;
        BackGroundTopLeftY = bgTopY;
        // Two hill pieces only when the first no longer covers the screen (BEPE.cs:442-446).
        TwoBackGroundsNeeded = bg1X < (int)(-ScreenWidth);
    }
}
