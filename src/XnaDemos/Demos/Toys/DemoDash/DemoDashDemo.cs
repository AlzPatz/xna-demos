using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Toys.DemoDash;

/// <summary>The two movement types. legacy Game1.cs:39-42</summary>
public enum DashMovement
{
    Curve = 0,
    Dash = 1,
}

/// <summary>
/// Port of legacy/DemoDash/DEMO Dash/Game1.cs: click to drop targets, then the man hops from target
/// to target along a bezier curve or a straight eased dash, with a ghost trail.
/// Year: Properties/AssemblyInfo.cs:13. 800x600 and 60 Hz: XNA 3.1's default back buffer and fixed
/// step (the original sets neither; see the README).
/// </summary>
[Demo("demo-dash", "DEMO Dash", DemoSections.Toys, 30, 2010,
      "Drop targets and watch the man curve or dash between them", 800, 600, 60)]
public sealed class DemoDashDemo : IDemo
{
    internal const int ScreenWidth = 800;
    internal const int ScreenHeight = 600;

    /// <summary>legacy Game1.cs:36</summary>
    internal const int NumTails = 20;
    /// <summary>Tails drawn: i = 9 down to 0. legacy Game1.cs:274</summary>
    internal const int TailsDrawn = 10;
    /// <summary>legacy Game1.cs:44</summary>
    internal const int NumPoints = 20;
    /// <summary>Counter step per update. legacy Game1.cs:62</summary>
    internal const float JumpSpeed = 0.04f;
    /// <summary>Man drawn at half size. legacy Game1.cs:276, :280</summary>
    internal const float ManScale = 0.5f;

    internal const string ControlsLine = "Left: add target  Middle or G: go  Right: clear  Enter: curve/dash  Space: trail";
    private const float ControlsSize = 15f;

    private ITexture _spriteMan = null!;
    private ITexture _spriteTarget = null!;

    private readonly Vector2[] _dashLocations = new Vector2[NumPoints]; // legacy Game1.cs:115
    private readonly Vector2[] _tails = new Vector2[NumTails];          // legacy Game1.cs:98-99
    private int _numPointsStored;   // legacy Game1.cs:45
    private int _currentPoint;      // legacy Game1.cs:47

    private float _x;               // linear 0..1, legacy Game1.cs:56
    // The eased t (legacy Game1.cs:57) is a local in Move: its value never carries between updates.
    private int _numberOfJumps;     // legacy Game1.cs:59
    private int _currentJump;       // legacy Game1.cs:60
    private float _a, _b;           // legacy Game1.cs:65-66
    private Vector2 _bezier;        // legacy Game1.cs:69-70

    /// <summary>legacy Game1.cs:37</summary>
    internal bool TailsOn { get; private set; } = true;
    /// <summary>legacy Game1.cs:42 (0 = CURVE)</summary>
    internal DashMovement Mode { get; private set; } = DashMovement.Curve;
    /// <summary>legacy Game1.cs:49</summary>
    internal bool Moving { get; private set; }
    /// <summary>legacy Game1.cs:52-53</summary>
    internal Vector2 ManPosition { get; private set; }
    internal int NumPointsStored => _numPointsStored;

    public bool WantsExit { get; private set; }

    public void Load(DemoContext ctx)
    {
        _spriteMan = ctx.Textures.Get("DemoDash/man");       // legacy Game1.cs:112
        _spriteTarget = ctx.Textures.Get("DemoDash/target"); // legacy Game1.cs:113
        WantsExit = false;
    }

    public void Update(float dt, InputFrame input)
    {
        if (input.IsDown(PadButton.Back)) WantsExit = true; // legacy Game1.cs:138-139

        // Add a target. legacy Game1.cs:147-155
        if (!Moving && input.WasPressed(MouseButton.Left))
        {
            _dashLocations[_currentPoint] = input.MousePosition;
            _currentPoint++;
            if (_currentPoint >= NumPoints) _currentPoint = 0;
            _numPointsStored++;
            if (_numPointsStored > NumPoints) _numPointsStored = NumPoints;
        }

        // Clear. legacy Game1.cs:157-161
        if (!Moving && input.WasPressed(MouseButton.Right))
        {
            _numPointsStored = 0;
            _currentPoint = 0;
        }

        // Toggle the trail. legacy Game1.cs:163-166
        if (!Moving && input.WasPressed(Key.Space)) TailsOn = !TailsOn;

        // Toggle CURVE/DASH. legacy Game1.cs:167-170
        if (!Moving && input.WasPressed(Key.Enter))
            Mode = Mode == DashMovement.Dash ? DashMovement.Curve : DashMovement.Dash;

        // Go: middle click as in the original (legacy Game1.cs:172), or G for trackpads.
        bool go = input.WasPressed(MouseButton.Middle) || input.WasPressed(Key.G);
        if (!Moving && go && _numPointsStored > 1)
        {
            Moving = true;
            _numberOfJumps = _numPointsStored - 1;  // legacy Game1.cs:175
            _currentJump = 1;
            _x = 0.0f;
            SetHop(); // legacy Game1.cs:181-186

            // Set up the tails. legacy Game1.cs:189-193
            for (int i = 0; i < NumTails; i++) _tails[i] = _dashLocations[_currentJump - 1];
        }

        if (Moving) Move();
    }

    /// <summary>legacy Game1.cs:196-252</summary>
    private void Move()
    {
        var p0 = _dashLocations[_currentJump - 1];
        var p2 = _dashLocations[_currentJump];
        if (Mode == DashMovement.Curve)
        {
            float t = DashPath.CurveEase(_x);                     // legacy Game1.cs:202
            ManPosition = DashPath.Quadratic(p0, _bezier, p2, t); // legacy Game1.cs:204-210
        }
        else
        {
            float t = DashPath.DashEase(_x);                                // legacy Game1.cs:214
            ManPosition = new Vector2(p0.X + (_a * t), p0.Y + (_b * t));    // legacy Game1.cs:215-216
        }

        // Update counters. legacy Game1.cs:219-241
        _x += JumpSpeed;
        if (_x > 1.0f)
        {
            _x = 0.0f;
            _currentJump++;
            if (_currentJump > _numberOfJumps)
            {
                _currentJump = 0;
                _numberOfJumps = 0;
                Moving = false;
            }
            else
            {
                SetHop();
            }
        }

        // Shift the tails. legacy Game1.cs:244-250
        for (int i = 0; i < NumTails - 1; i++) _tails[NumTails - 1 - i] = _tails[NumTails - 2 - i];
        _tails[0] = ManPosition;
    }

    /// <summary>A, B and the bezier control point for the current hop. legacy Game1.cs:181-186, :234-239</summary>
    private void SetHop()
    {
        var p0 = _dashLocations[_currentJump - 1];
        var p2 = _dashLocations[_currentJump];
        _a = p2.X - p0.X;
        _b = p2.Y - p0.Y;
        _bezier = DashPath.ControlPoint(p0, p2, DashPath.BezLength);
    }

    public void Draw(IDraw2D d)
    {
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), Colour.CornflowerBlue); // legacy Game1.cs:263

        // Targets, top-left at each point. legacy Game1.cs:267-270
        for (int i = 0; i < _numPointsStored; i++)
            d.Sprite(_spriteTarget, _dashLocations[i], Colour.White);

        var origin = new Vector2(_spriteMan.Width / 2.0f, _spriteMan.Height / 2.0f);

        // Ghost trail. legacy Game1.cs:272-277
        if (TailsOn && Moving)
        {
            for (int i = TailsDrawn - 1; i >= 0; i--)
                d.Sprite(_spriteMan, _tails[i], null, Colour.White, 0.0f, origin, ManScale, SpriteFlip.None, 1.0f);
        }

        // The man. legacy Game1.cs:279-280
        if (Moving)
            d.Sprite(_spriteMan, ManPosition, null, Colour.White, 0.0f, origin, ManScale, SpriteFlip.None, 1.0f);

        d.Text(ControlsLine, new Vector2(ScreenWidth / 2f, ScreenHeight - 20f), Colour.White, ControlsSize, TextAlign.Centre);
    }

    public void Unload() { }
}
