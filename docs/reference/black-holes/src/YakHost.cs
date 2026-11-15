using Yak2D;

namespace GameTest;

/// <summary>
/// The only file that touches Yak2D: window, 1024x768 virtual surface letterboxed into the
/// window, and the adapter from Yak2D input to <see cref="IInputSource"/>.
/// </summary>
internal sealed class YakHost : IApplication
{
    public const string WindowTitle = "Black Holes And Ass Steriods";

    private readonly global::GravityWell.GravityWell _game;
    private readonly Yak2DInputSource _input = new();

    private IRenderTarget? _surface;
    private IViewport? _viewport;
    private int _lastWindowWidth = -1;
    private int _lastWindowHeight = -1;
    private bool _fullscreen;

    private readonly global::GravityWell.LaunchOptions _options;
    private readonly Dictionary<string, ITexture> _textures = new();
    private SpriteLayer? _sprites;
    private IDrawStage? _drawStage;
    private ICamera2D? _camera;

    // F3 background (P6): Neb blurred by RadialBlurFragment into its own Neb-sized target, which the
    // step-0 "Neb" quad then samples instead of the plain texture.
    private ICustomShaderStage? _blurStage;
    private IRenderTarget? _nebBlurred;

    // --capture: one fixed step per Update, a surface readback every CaptureEverySteps steps.
    public const int CaptureEverySteps = 60;
    // Provisional: how many extra updates to wait for outstanding readbacks after the last step
    // before exiting anyway (2 s at 60 Hz; the manager's note says the callback comes a frame later).
    private const int MaxCaptureWaitUpdates = 120;
    private readonly IdleInputSource _idle = new();
    private ISurfaceCopyStage? _captureStage;
    private int _captureSteps;
    private int _captureWaitUpdates;
    private int _capturePendingStep = -1;
    private readonly Queue<int> _captureOutstanding = new();
    private readonly object _captureLock = new();

    private YakHost(global::GravityWell.GravityWell game, global::GravityWell.LaunchOptions options)
    {
        _game = game;
        _options = options;
    }

    public static void Run(global::GravityWell.GravityWell game, global::GravityWell.LaunchOptions options)
    {
        if (options.CaptureDir != null) Directory.CreateDirectory(options.CaptureDir);
        Launcher.Run(new YakHost(game, options));
    }

    public StartupConfig Configure()
    {
        return new StartupConfig
        {
            PreferredGraphicsApi = GraphicsApi.SystemDefault,
            WindowState = DisplayState.Normal,
            WindowPositionX = 100,
            WindowPositionY = 100,
            WindowWidth = Letterbox.VirtualWidth,
            WindowHeight = Letterbox.VirtualHeight,
            WindowIsResizable = true,
            WindowTitle = WindowTitle,
            SyncToVerticalBlank = true,
            // Yak2D calls Update once per frame with the real elapsed time;
            // FixedStepClock turns that into fixed 1/60 s steps.
            UpdatePeriodType = UpdatePeriod.Variable,
            ProcessFractionalUpdatesBeforeDraw = false,
            FixedOrSmallestUpdateTimeStepInSeconds = FixedStepClock.StepSeconds,
            RequireAtleastOneUpdatePerDraw = true,
            FpsCalculationUpdatePeriod = 1.0f,
            TextureFolderRootName = "assets",
            FontFolder = "fonts",
        };
    }

    public void OnStartup() { }

    public bool CreateResources(IServices yak)
    {
        _surface = yak.Surfaces.CreateRenderTarget(Letterbox.VirtualWidth, Letterbox.VirtualHeight);
        _lastWindowWidth = -1;
        _lastWindowHeight = -1;
        _viewport = null;

        // Throws FileNotFoundException naming the missing PNG: startup fails loudly.
        var paths = TextureTable.ResolvePaths(Path.Combine(AppContext.BaseDirectory, "assets", "textures"));
        var sizes = new Dictionary<string, System.Numerics.Vector2>(paths.Count);
        _textures.Clear();
        foreach (var (name, path) in paths)
        {
            // Plain loader: no flip, no premultiply (Yak2D 1.3.0 loads the right way up).
            using (var stream = File.OpenRead(path))
                _textures[name] = yak.Surfaces.LoadTexture(stream, SamplerType.Linear, false);
            sizes[name] = TextureTable.ReadPngSize(path);
        }
        _sprites = new SpriteLayer(sizes);

        // Blur target at Neb's own size (768x576): a surface separate from the Neb source and _surface,
        // since Yak2D throws when one surface is both input and target.
        _nebBlurred = yak.Surfaces.CreateRenderTarget((uint)sizes["Neb"].X, (uint)sizes["Neb"].Y);
        // GLSL 450 embedded as Shaders/RadialBlurFragment.glsl, compiled at runtime; one texture uniform
        // (Texture_Texture at binding 0, Sampler_Texture at binding 1), no data uniform.
        _blurStage = yak.Stages.CreateCustomShaderStage(RadialBlur.ShaderName, AssetSourceEnum.Embedded,
            new[] { new ShaderUniformDescription { Name = "Texture", UniformType = ShaderUniformType.Texture, SizeInBytes = 0 } },
            BlendState.Override, useSpirvCompile: true);

        // BlendState.Alpha: non-premultiplied SrcAlpha / InvSrcAlpha, as XNA 2's SpriteBlendMode.AlphaBlend.
        _drawStage = yak.Stages.CreateDrawStage(true, BlendState.Alpha);
        _camera = yak.Cameras.CreateCamera2D(Letterbox.VirtualWidth, Letterbox.VirtualHeight, 1f);

        if (_options.Capture)
        {
            // The final bool's meaning isn't in the project's Yak2D facts; false is provisional.
            _captureStage = yak.Stages.CreateSurfaceCopyDataStage(
                Letterbox.VirtualWidth, Letterbox.VirtualHeight, OnSurfaceData, false);
        }
        return true;
    }

    public bool Update(IServices yak, float timeSinceLastUpdateSeconds)
    {
        if (_options.Capture) return UpdateCapture(yak);

        _input.Refresh(yak.Input);
        _game.Tick(timeSinceLastUpdateSeconds, _input);
        _game.Sound?.Update();

        if (_game.FullscreenToggleRequested)
        {
            _fullscreen = !_fullscreen;
            yak.Display.SetDisplayState(_fullscreen ? DisplayState.BorderlessFullScreen : DisplayState.Normal);
            _game.AcknowledgeFullscreenToggle();
        }

        UpdateViewport(yak);

        // Returning false asks Yak2D to shut down.
        return !_game.ExitRequested;
    }

    public void PreDrawing(IServices yak, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds) { }

    public void Drawing(IDrawing drawing, IFps fps, IInput input, ICoordinateTransforms transforms,
                        float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        if (_sprites == null || _drawStage == null) return;

        _sprites.BeginFrame();
        if (_options.SpriteTest) SpriteTestScene.Draw(_sprites);
        // Menu: only the original art, stretched to the full virtual screen (1794).
        else if (_game.Menu) _sprites.DrawStretched("menu", 0, 0, Letterbox.VirtualWidth, Letterbox.VirtualHeight);
        else PlayfieldRenderer.Draw(_sprites, _game.Sim, _game.DisplayBackground);

        // Position is the quad centre in screen space (centre origin, y up; provisional, see SpriteMath.XnaToYak).
        // The "Neb" quad (only drawn when DisplayBackground is on) samples the blurred target.
        foreach (var q in _sprites.Quads)
        {
            ITexture tex = q.Texture == "Neb" && _nebBlurred != null ? _nebBlurred : _textures[q.Texture];
            drawing.Helpers.DrawTexturedQuad(_drawStage, CoordinateSpace.Screen, tex, q.Tint,
                q.CentreYak, q.Width, q.Height, q.Depth, q.Layer, q.Rotation,
                0f, 0f, 1f, 1f, TextureCoordinateMode.None);
        }
    }

    public void Rendering(IRenderQueue queue, IRenderTarget windowRenderTarget)
    {
        if (_surface == null) return;

        // F3 on: blur Neb into its own target before the draw stage samples it. Only one texture
        // uniform is declared, so slots 1-3 are null. Off: nothing queued, same path as P4.
        if (_game.DisplayBackground && _blurStage != null && _nebBlurred != null)
            queue.CustomShader(_blurStage, _textures["Neb"], null, null, null, _nebBlurred);

        queue.ClearColour(_surface, Colour.Black);
        if (_drawStage != null && _camera != null) queue.Draw(_drawStage, _camera, _surface);

        // --capture: read the finished virtual surface back; OnSurfaceData gets it later.
        if (_captureStage != null && _capturePendingStep >= 0)
        {
            queue.CopySurfaceData(_captureStage, _surface);
            lock (_captureLock) _captureOutstanding.Enqueue(_capturePendingStep);
            _capturePendingStep = -1;
        }

        // Black bars, then the virtual surface scaled into the centred viewport.
        queue.ClearColour(windowRenderTarget, Colour.Black);
        if (_viewport != null) queue.SetViewport(_viewport);
        queue.Copy(_surface, windowRenderTarget);
        queue.RemoveViewport();
    }

    public void Shutdown()
    {
        _game.Sound?.Dispose();
    }

    public void ProcessMessage(FrameworkMessage msg, IServices yak) { }

    /// <summary>
    /// --capture: ignore real time and run exactly one fixed step per call with no input, mark a
    /// readback every <see cref="CaptureEverySteps"/> steps, and exit after N steps once no
    /// readback is outstanding.
    /// </summary>
    private bool UpdateCapture(IServices yak)
    {
        if (_captureSteps < _options.CaptureFrames)
        {
            // FixedStepClock turns exactly StepSeconds into exactly one step.
            int ran = _game.Tick(FixedStepClock.StepSeconds, _idle);
            _captureSteps += ran;
            if (ran > 0 && _captureSteps % CaptureEverySteps == 0) _capturePendingStep = _captureSteps;
        }
        _game.Sound?.Update();
        UpdateViewport(yak);

        if (_game.ExitRequested) return false;
        if (_captureSteps < _options.CaptureFrames) return true;

        int outstanding;
        lock (_captureLock) outstanding = _captureOutstanding.Count;
        if (_capturePendingStep < 0 && outstanding == 0) return false;

        if (++_captureWaitUpdates > MaxCaptureWaitUpdates)
        {
            Console.Error.WriteLine($"--capture: exiting with {outstanding} surface readback(s) never returned by Yak2D.");
            return false;
        }
        return true;
    }

    /// <summary>
    /// Readback callback for --capture: converts the pixels (Yak2D 1.3.0 TextureData: normalised
    /// RGBA Vector4s, top-left first) to RGBA bytes and writes frame_&lt;step&gt;.png.
    /// </summary>
    private void OnSurfaceData(TextureData data)
    {
        int step;
        lock (_captureLock)
            step = _captureOutstanding.Count > 0 ? _captureOutstanding.Dequeue() : -1;

        if (step < 0 || _options.CaptureDir == null) return;
        int w = (int)data.Width, h = (int)data.Height;
        var rgba = CaptureFiles.ToRgbaBytes(data.Pixels, w, h);
        CaptureFiles.Write(_options.CaptureDir, step, w, h, rgba);
    }

    /// <summary>No keys, no buttons, sticks at rest: the --capture input.</summary>
    private sealed class IdleInputSource : IInputSource
    {
        public float LeftStickX => 0f;
        public float LeftStickY => 0f;
        public bool IsKeyDown(Key k) => false;
        public bool IsPadButtonDown(PadButton b) => false;
    }

    private void UpdateViewport(IServices yak)
    {
        int w = (int)yak.Display.WindowResolutionWidth;
        int h = (int)yak.Display.WindowResolutionHeight;
        if (w <= 0 || h <= 0)
        {
            w = Letterbox.VirtualWidth;
            h = Letterbox.VirtualHeight;
        }
        if (w == _lastWindowWidth && h == _lastWindowHeight) return;
        _lastWindowWidth = w;
        _lastWindowHeight = h;

        var r = Letterbox.Compute(w, h);
        _viewport = r.Width > 0 && r.Height > 0
            ? yak.Stages.CreateViewport((uint)r.X, (uint)r.Y, (uint)r.Width, (uint)r.Height)
            : null;
    }

    /// <summary>Maps our keys and pad buttons to Yak2D's, reading the first connected gamepad.</summary>
    private sealed class Yak2DInputSource : IInputSource
    {
        private IInput? _input;
        private int? _pad;

        public float LeftStickX { get; private set; }
        public float LeftStickY { get; private set; }

        public void Refresh(IInput input)
        {
            _input = input;
            _pad = null;
            foreach (var id in input.ConnectedGamepadIds())
            {
                _pad = id;
                break;
            }

            if (_pad is int p)
            {
                LeftStickX = input.GamepadAxisValue(p, GamepadAxis.LeftX);
                // SDL reports stick Y down-positive; the game uses XNA's up-positive.
                // Provisional: verify the sign against a real pad.
                LeftStickY = -input.GamepadAxisValue(p, GamepadAxis.LeftY);
            }
            else
            {
                LeftStickX = 0f;
                LeftStickY = 0f;
            }
        }

        public bool IsKeyDown(Key k) => _input != null && _input.IsKeyCurrentlyPressed(Map(k));

        public bool IsPadButtonDown(PadButton b) =>
            _input != null && _pad is int p && _input.IsGamepadButtonCurrentlyPressed(p, Map(b));

        private static KeyCode Map(Key k) => k switch
        {
            Key.Enter => KeyCode.Enter,
            Key.Escape => KeyCode.Escape,
            Key.Left => KeyCode.Left,
            Key.Right => KeyCode.Right,
            Key.Up => KeyCode.Up,
            Key.Space => KeyCode.Space,
            Key.OemPlus => KeyCode.Plus,
            Key.OemMinus => KeyCode.Minus,
            Key.PageUp => KeyCode.PageUp,
            Key.PageDown => KeyCode.PageDown,
            Key.Home => KeyCode.Home,
            Key.End => KeyCode.End,
            Key.F1 => KeyCode.F1,
            Key.F2 => KeyCode.F2,
            Key.F3 => KeyCode.F3,
            Key.F11 => KeyCode.F11,
            Key.LeftAlt => KeyCode.AltLeft,
            Key.RightAlt => KeyCode.AltRight,
            _ => throw new ArgumentOutOfRangeException(nameof(k), k, null),
        };

        private static GamepadButton Map(PadButton b) => b switch
        {
            PadButton.Start => GamepadButton.Start,
            PadButton.Back => GamepadButton.Back,
            PadButton.A => GamepadButton.A,
            PadButton.Y => GamepadButton.Y,
            PadButton.DPadUp => GamepadButton.DPadUp,
            PadButton.DPadDown => GamepadButton.DPadDown,
            PadButton.DPadLeft => GamepadButton.DPadLeft,
            PadButton.DPadRight => GamepadButton.DPadRight,
            PadButton.LeftStick => GamepadButton.LeftStick,
            PadButton.RightStick => GamepadButton.RightStick,
            _ => throw new ArgumentOutOfRangeException(nameof(b), b, null),
        };
    }
}
