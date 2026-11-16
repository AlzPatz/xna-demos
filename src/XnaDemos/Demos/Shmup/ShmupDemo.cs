using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Shmup;

/// <summary>
/// Port of legacy/Shmup/PhonoSmush (Game1.cs, LevelDirector.cs): a zoomed-out tunnel of two tile
/// layers scrolling left, drawn through a camera that slowly rotates toward random angles, with
/// Phono steering up and down while coloured buttons drift past. No shooting or collision, as in
/// the original. The debug text overlay (LevelDirector.cs:213-220) and the FPS counter are dropped.
/// 1280x720: Game1.cs:39-40. Fixed 60 Hz because Phono and the buttons move per update.
/// </summary>
[Demo("shmup", "Shmup", DemoSections.Toys, 40, 2010, "PhonoShmup prototype, with MistaMerlin", 1280, 720, 60,
      Controls = new[]
      {
          "Up Down / W S / D-pad / left stick: move Phono",
          "Pad Back: back to launcher",
      },
      HintCorner = ScreenCorner.BottomRight)]
public sealed class ShmupDemo : IDemo
{
    internal const int ScreenWidth = 1280;  // legacy Game1.cs:39
    internal const int ScreenHeight = 720;  // legacy Game1.cs:40

    /// <summary>legacy LevelDirector.cs:37</summary>
    internal const int BorderTop = 60;
    /// <summary>legacy LevelDirector.cs:38</summary>
    internal const int BorderBottom = 660;
    /// <summary>Radians; the most the rotation span can be per update. legacy LevelDirector.cs:41</summary>
    internal const float RotationFactor = 0.0025f;
    /// <summary>Rotation targets are drawn with Next(-45, 45) degrees. legacy LevelDirector.cs:167</summary>
    internal const int TargetMinDegrees = -45;
    internal const int TargetMaxDegreesExclusive = 45;
    /// <summary>Phono's start x; y is half the screen height. legacy LevelDirector.cs:50</summary>
    internal const float PhonoStartX = 200;

    /// <summary>Pad stick deflection that counts as Up/Down. Provisional: the original read the stick but never used it (LevelDirector.cs:90-99).</summary>
    internal const float StickThreshold = 0.5f;

    private ShmupBackLayer _backLayer = null!;
    private ShmupForeLayer _foreLayer = null!;
    private ShmupPhono _phono = null!;
    private ShmupButtonManager _buttonManager = null!;
    private Random _random = null!;

    // Rotation state. legacy LevelDirector.cs:28-34
    private float _rotationSpan;
    private float _targetRotation;
    private float _currentRotation;
    private bool _rotateDirection;
    private float _rotateDistance;

    public bool WantsExit { get; private set; }

    internal float Rotation => _currentRotation;
    internal float RotationSpan => _rotationSpan;
    internal float TargetRotation => _targetRotation;
    internal Vector2 PhonoPosition => _phono.Position;
    internal Matrix3x2 CameraTransform => ShmupCamera.Transform(_currentRotation);
    internal ShmupBackLayer BackLayer => _backLayer;
    internal ShmupForeLayer ForeLayer => _foreLayer;
    internal ShmupButtonManager ButtonManager => _buttonManager;

    public void Load(DemoContext ctx)
    {
        _random = ctx.Random;

        // Textures (legacy LevelDirector.cs:79-83). The original's 1x1 texture (:79) was never drawn, so it is not loaded.
        var phonoTex = ctx.Textures.Get("Shmup/PhonoFlyMid_140x80");
        var buttonTex = new ITexture[4];
        buttonTex[(int)ShmupColour.Blue] = ctx.Textures.Get("Shmup/ButtonBlue_50x50");
        buttonTex[(int)ShmupColour.Red] = ctx.Textures.Get("Shmup/ButtonRed_50x50");
        buttonTex[(int)ShmupColour.Green] = ctx.Textures.Get("Shmup/ButtonGreen_50x50");
        buttonTex[(int)ShmupColour.Yellow] = ctx.Textures.Get("Shmup/ButtonYellow_50x50");
        var backTex = ctx.Textures.Get("Shmup/ShmupBG_128x128");
        var foreTex = ctx.Textures.Get("Shmup/ShmupFG-MG_256x256");

        // legacy LevelDirector.cs:43-53
        _buttonManager = new ShmupButtonManager(buttonTex, _random, ScreenWidth);
        _phono = new ShmupPhono(phonoTex);
        _backLayer = new ShmupBackLayer(backTex, _random);
        _foreLayer = new ShmupForeLayer(foreTex, _random);
        _phono.Position = new Vector2(PhonoStartX, ScreenHeight / 2); // legacy LevelDirector.cs:50

        // Start with span 0 and distance 0, so the first update picks a direction. legacy LevelDirector.cs:29-34
        _rotationSpan = 0f;
        _targetRotation = 0f;
        _currentRotation = 0f;
        _rotateDirection = false;
        _rotateDistance = 0f;
        WantsExit = false;
    }

    /// <summary>
    /// legacy LevelDirector.Update (LevelDirector.cs:86-149). Note: the original ran this twice per
    /// frame (Game1.cs:98 calls it and Game1.cs:100 updates it again as a component added at :47);
    /// this port runs it once per 60 Hz step, at the per-update speeds the code states.
    /// </summary>
    public void Update(float dt, InputFrame input)
    {
        if (input.IsDown(PadButton.Back)) WantsExit = true; // legacy Game1.cs:92-93

        float ms = dt * 1000f; // ElapsedGameTime.TotalMilliseconds

        // Phono movement: Down wins over Up. legacy LevelDirector.cs:103-114. W/S, the d-pad and the
        // stick are added; the original read only the arrow keys.
        bool down = input.IsDown(Key.Down) || input.IsDown(Key.S) || input.IsDown(PadButton.DPadDown)
                    || input.LeftStick.Y > StickThreshold;
        bool up = input.IsDown(Key.Up) || input.IsDown(Key.W) || input.IsDown(PadButton.DPadUp)
                  || input.LeftStick.Y < -StickThreshold;
        if (down) _phono.Trajectory = new Vector2(0, 1) * ShmupPhono.SpeedPx;       // legacy LevelDirector.cs:105
        else if (up) _phono.Trajectory = new Vector2(0, -1) * ShmupPhono.SpeedPx;   // legacy LevelDirector.cs:109
        else _phono.Trajectory = Vector2.Zero;                                       // legacy LevelDirector.cs:113

        Collision(); // legacy LevelDirector.cs:117

        // Rotation of the level toward a random target. legacy LevelDirector.cs:120-142
        if (_rotateDirection) _rotateDistance -= _rotationSpan;
        else _rotateDistance += _rotationSpan;

        if (_currentRotation > (2 * Math.PI) || _currentRotation < -(2 * Math.PI))
            _currentRotation = 0.0001f; // legacy LevelDirector.cs:131

        if (_rotateDistance <= 0.0f) SetNewDirection();
        else _currentRotation += _rotationSpan;

        // legacy LevelDirector.cs:145-148
        _backLayer.Update(ms);
        _foreLayer.Update(ms);
        _phono.Update(ms);
        _buttonManager.Update(ms, _currentRotation);
    }

    /// <summary>Keep Phono between the borders. legacy LevelDirector.cs:152-162</summary>
    private void Collision()
    {
        if (_phono.Position.Y < BorderTop)
            _phono.Position.Y = BorderTop;
        else if (_phono.Position.Y > BorderBottom - _phono.Height)
            _phono.Position.Y = BorderBottom - _phono.Height;
    }

    /// <summary>legacy LevelDirector.cs:164-189</summary>
    private void SetNewDirection()
    {
        int degrees = _random.Next(TargetMinDegrees, TargetMaxDegreesExclusive); // legacy LevelDirector.cs:167
        _targetRotation = (float)DegreeToRadian(degrees);

        _rotateDistance = Math.Abs(_targetRotation - _currentRotation);

        _rotationSpan = (float)(RotationFactor * _random.NextDouble()); // legacy LevelDirector.cs:173
        if (_targetRotation - _currentRotation < 0) _rotationSpan *= -1;

        // legacy LevelDirector.cs:179-186
        _rotateDirection = !(_targetRotation <= _currentRotation);

        _buttonManager.MileStoneReached(_rotationSpan); // legacy LevelDirector.cs:188
    }

    /// <summary>legacy Helper.cs:10-13</summary>
    internal static double DegreeToRadian(double angle) => Math.PI * angle / 180.0;

    public void Draw(IDraw2D d)
    {
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), Colour.CornflowerBlue); // legacy Game1.cs:109

        // legacy LevelDirector.cs:195-212
        d.Begin(CameraTransform);
        _backLayer.Draw(d);
        _foreLayer.Draw(d);
        _buttonManager.Draw(d);
        _phono.Draw(d);
        d.End();
    }

    public void Unload() { }
}
