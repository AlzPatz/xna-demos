using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Toys.Ripple;

/// <summary>
/// Port of legacy/Fast2DRipple/Fast2DRippleProgram/Fast2DRippleProgram/Game1.cs: a 240x136 CPU
/// height field with random rain, stretched over the 800x480 screen. The original's touch points
/// are replaced by the left mouse button (press, or drag while held).
/// Year: Properties/AssemblyInfo.cs:12. 800x480: Game1.cs:86-87. 30 Hz: Game1.cs:72.
/// </summary>
[Demo("ripple", "Fast 2D Ripple", DemoSections.Toys, 20, 2011,
      "Rain on a pond: a CPU height-field ripple you can stir", 800, 480, 30,
      Controls = new[]
      {
          "Mouse: press or drag the left button for ripples",
      },
      HintCorner = ScreenCorner.TopRight)]
public sealed class RippleDemo : IDemo
{
    /// <summary>Grid size. legacy Game1.cs:39-40</summary>
    internal const int GridWidth = 240;
    internal const int GridHeight = 136;

    /// <summary>Screen size the grid is stretched over. legacy Game1.cs:86-87, :245</summary>
    internal const float ScreenWidth = 800.0f;
    internal const float ScreenHeight = 480.0f;

    /// <summary>legacy Game1.cs:58 ("Must be zero")</summary>
    internal const float BaseHeight = 0.0f;
    /// <summary>legacy Game1.cs:59</summary>
    internal const float TouchHeight = 0.9f;
    /// <summary>legacy Game1.cs:61</summary>
    internal const float MaxHeight = 1.5f;
    /// <summary>legacy Game1.cs:62</summary>
    internal const float MinHeight = -1.0f;

    /// <summary>Rain falls when rnd.Next(100) &lt; 40. legacy Game1.cs:137</summary>
    internal const int RainChanceOutOf = 100;
    internal const int RainChance = 40;
    /// <summary>Drop height 0.2 + 1.5 * NextDouble. legacy Game1.cs:144</summary>
    internal const float RainBase = 0.2f;
    internal const float RainRange = 1.5f;

    internal const string ControlsLine = "Left mouse: press or drag to make ripples";
    private const float ControlsSize = 15f;

    private Random _rnd = new(0);
    private byte[] _pixels = new byte[GridWidth * GridHeight * 4];
    private Vector2 _lastMouse;

    internal RippleSim Sim { get; private set; } = new(GridWidth, GridHeight, BaseHeight);
    internal IDynamicTexture? Texture { get; private set; }

    public bool WantsExit => false;

    public void Load(DemoContext ctx)
    {
        Sim = new RippleSim(GridWidth, GridHeight, BaseHeight);               // legacy Game1.cs:89
        Texture = ctx.Textures.CreateDynamic("ripple", GridWidth, GridHeight); // legacy Game1.cs:91
        _pixels = new byte[GridWidth * GridHeight * 4];
        _rnd = ctx.Random; // replaces the unseeded new Random() at legacy Game1.cs:64
        _lastMouse = Vector2.Zero;
    }

    public void Update(float dt, InputFrame input)
    {
        Sim.UpdateRipple(); // legacy Game1.cs:134

        var buf = Sim.Current;

        // Random rain. legacy Game1.cs:137-147
        if (_rnd.Next(RainChanceOutOf) < RainChance)
        {
            int a = _rnd.Next(GridWidth);
            int b = _rnd.Next(GridHeight);
            if (a > 2 && a < GridWidth - 3 && b > 2 && b < GridHeight - 3)
                buf[(b * GridWidth) + a] = (float)(RainBase + (RainRange * _rnd.NextDouble()));
        }

        // Touch: just touched, or moved while held. legacy Game1.cs:150-152
        var mouse = input.MousePosition;
        bool held = input.IsDown(MouseButton.Left);
        if (input.WasPressed(MouseButton.Left) || (held && mouse != _lastMouse))
            Disturb(mouse);
        _lastMouse = mouse;

        // Colour array, uploaded once per step (the original did this in Draw). legacy Game1.cs:234-239
        for (int i = 0; i < GridWidth * GridHeight; i++)
        {
            var c = RippleSim.ConvertNumberToRGB(buf[i], MaxHeight, MinHeight);
            int p = i * 4;
            _pixels[p] = c.R;
            _pixels[p + 1] = c.G;
            _pixels[p + 2] = c.B;
            _pixels[p + 3] = 255;
        }
        Texture?.SetPixels(_pixels);
    }

    /// <summary>
    /// legacy Game1.cs:176-217: screen to grid, then the original's diamond of assignments
    /// (13 writes; x+2 is written twice and x-2 never, as in the original).
    /// </summary>
    private void Disturb(Vector2 screen)
    {
        int x = (int)((screen.X / ScreenWidth) * GridWidth);   // legacy Game1.cs:178
        int y = (int)((screen.Y / ScreenHeight) * GridHeight); // legacy Game1.cs:179
        if (!(x > 2 && x < GridWidth - 3 && y > 2 && y < GridHeight - 3)) return; // legacy Game1.cs:181

        const int w = GridWidth;
        var b = Sim.Current;
        b[(y * w) + x] = TouchHeight;
        b[(y * w) + x + 1] = TouchHeight;
        b[(y * w) + x - 1] = TouchHeight;
        b[((y + 1) * w) + x] = TouchHeight;
        b[((y - 1) * w) + x] = TouchHeight;

        b[((y - 2) * w) + x] = TouchHeight;
        b[((y - 1) * w) + x - 1] = TouchHeight;
        b[((y - 1) * w) + x + 1] = TouchHeight;
        b[(y * w) + x + 2] = TouchHeight;
        b[(y * w) + x + 2] = TouchHeight;
        b[((y + 1) * w) + x - 1] = TouchHeight;
        b[((y + 1) * w) + x + 1] = TouchHeight;
        b[((y + 2) * w) + x] = TouchHeight;
    }

    public void Draw(IDraw2D d)
    {
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), Colour.CornflowerBlue); // legacy Game1.cs:242
        if (Texture != null)
            d.Sprite(Texture, new RectangleF(0, 0, ScreenWidth, ScreenHeight), null, Colour.White); // legacy Game1.cs:245
        d.Text(ControlsLine, new Vector2(ScreenWidth / 2f, ScreenHeight - 20f), Colour.White, ControlsSize, TextAlign.Centre);
    }

    public void Unload() { }
}
