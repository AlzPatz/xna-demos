using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Toys.VerletRope;

/// <summary>
/// Port of legacy/VerletRope/Verlet Integration Test - Rope/Verlet Integration Test - Rope/Game1.cs:
/// a 50-node Verlet rope pinned at the top with a heavy ball on the end. The original dragged the
/// ball with a touch point; here the left mouse button does.
/// Year: Properties/AssemblyInfo.cs:12 ("Copyright (c) Microsoft 2011"). 480x800: Game1.cs:41-42.
/// 30 Hz: Game1.cs:38 (TimeSpan.FromTicks(333333)).
/// </summary>
[Demo("verlet-rope", "Verlet Rope", DemoSections.Toys, 10, 2011,
      "A swinging Verlet-integrated rope with a ball you can drag", 480, 800, 30,
      Controls = new[]
      {
          "Mouse: hold the left button to drag the ball",
      },
      HintCorner = ScreenCorner.TopRight)]
public sealed class VerletRopeDemo : IDemo
{
    /// <summary>Virtual size. legacy Game1.cs:41-42</summary>
    internal const int ScreenWidth = 480;
    internal const int ScreenHeight = 800;

    /// <summary>Rope piece drawn at (x-2, y-2). legacy Game1.cs:125</summary>
    internal const float RopePieceOffset = 2.0f;
    /// <summary>Ball drawn at (x-12.5, y-12.5). legacy Game1.cs:127</summary>
    internal const float BallOffset = 12.5f;

    internal const string ControlsLine = "Hold left mouse: drag the ball";
    private const float ControlsSize = 15f;

    private ITexture _ropePiece = null!;
    private ITexture _mass = null!;

    internal Rope Rope { get; private set; } = new();

    public bool WantsExit => false;

    public void Load(DemoContext ctx)
    {
        _ropePiece = ctx.Textures.Get("VerletRope/ropepiece"); // legacy Game1.cs:66
        _mass = ctx.Textures.Get("VerletRope/circle");         // legacy Game1.cs:67
        Rope = new Rope();                                     // legacy Game1.cs:72
    }

    public void Update(float dt, InputFrame input)
    {
        // Move ball: the mouse replaces the first touch point. legacy Game1.cs:95-99
        if (input.IsDown(MouseButton.Left))
        {
            Rope.End.XCurrent = input.MousePosition.X;
            Rope.End.YCurrent = input.MousePosition.Y;
        }

        // legacy Game1.cs:101-106
        for (int j = 0; j < Rope.NumVerletSteps; j++)
        {
            Rope.VerletIntegrationStep(dt);
            Rope.SatisfyConstraints();
        }
    }

    public void Draw(IDraw2D d)
    {
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), Colour.CornflowerBlue); // legacy Game1.cs:118

        // A rope piece on every segment except the end, which is the ball. legacy Game1.cs:123-127
        var segs = Rope.Segments;
        for (int i = 0; i < Rope.NumSegments - 1; i++)
            d.Sprite(_ropePiece, new Vector2(segs[i].XCurrent - RopePieceOffset, segs[i].YCurrent - RopePieceOffset), Colour.White);
        d.Sprite(_mass, new Vector2(Rope.End.XCurrent - BallOffset, Rope.End.YCurrent - BallOffset), Colour.White);

        // The original's FPS readout (Game1.cs:128) is replaced by the controls line.
        d.Text(ControlsLine, new Vector2(ScreenWidth / 2f, ScreenHeight - 20f), Colour.Black, ControlsSize, TextAlign.Centre);
    }

    public void Unload() { }
}
