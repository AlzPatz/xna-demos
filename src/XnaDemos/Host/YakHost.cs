using System.Numerics;
using Yak2D;
using Fw = XnaDemos.Framework;

namespace XnaDemos.Host;

/// <summary>
/// The Yak2D application: a 1280x720 resizable window, one render target per distinct virtual
/// size (letterboxed into the window), and submission of the shell's recorded draw commands, plus an
/// optional post-process shader for demos that implement Fw.IPostProcess and an optional 3D canvas
/// (the finished surface on a quad seen through a perspective camera, MeshRender stage) for demos
/// whose Fw.ICanvas3D hook is active (none: unchanged output).
/// Everything else is plain C# in Framework/.
/// </summary>
internal sealed class YakHost : IApplication
{
    public const string WindowTitle = "XNA Demos";
    public const int WindowWidth = 1280;
    public const int WindowHeight = 720;

    /// <summary>Every command goes on this one draw-stage layer (G1: Yak2D drops layers above 9).</summary>
    public const int Layer = 0;

    /// <summary>
    /// Depth of the first command in a frame. Yak2D sorts depth descending within a layer, so each
    /// later command gets a strictly lower depth and draws on top (painter's order, G1).
    /// </summary>
    public const float FirstDepth = 1f - DepthStep;

    /// <summary>Depth decrement per command; room for 99,999 commands per frame (BH SpriteLayer).</summary>
    public const float DepthStep = 1e-5f;

    // --capture: one fixed step per Update, a surface readback every CaptureEverySteps steps and at the last.
    public const int CaptureEverySteps = 60;
    // Provisional (BH): extra updates to wait for outstanding readbacks before exiting anyway (2 s at 60 Hz).
    private const int MaxCaptureWaitUpdates = 120;

    private sealed class SizeResources
    {
        public required IRenderTarget Target;
        public required ICamera2D Camera;
        public ISurfaceCopyStage? CaptureStage;
        /// <summary>Post-process output, same size as Target; made only once a demo asks for an effect (G2: input != target).</summary>
        public IRenderTarget? PostTarget;
        /// <summary>3D canvas output, same size as Target; made only once a demo's canvas hook is active (input != target).</summary>
        public IRenderTarget? CanvasTarget;
        /// <summary>The 3D canvas camera, aspect = this size's width / height; its view is set every frame.</summary>
        public ICamera3D? Camera3D;
    }

    private readonly Fw.LauncherShell _shell;
    private readonly Fw.SoundManager _sound;
    private readonly string _baseDir;
    private readonly LaunchOptions _options;
    private readonly Fw.DrawRecorder _recorder = new();
    private readonly YakInputSource _input = new();
    private readonly IdleInputSource _idle = new();

    private readonly Dictionary<(int W, int H), SizeResources> _sizes = new();
    private SizeResources? _current;
    private (int W, int H) _currentSize;
    private IDrawStage? _drawStage;

    private IViewport? _viewport;
    private (int W, int H, int VW, int VH) _viewportFor = (-1, -1, -1, -1);
    private bool _fullscreen;

    private readonly Dictionary<(string Name, bool Point), ITexture> _assetTextures = new();
    private readonly Dictionary<Fw.IDynamicTexture, (int Version, bool Point, ITexture Texture)> _dynamicTextures = new();
    private readonly HashSet<string> _failedTextures = new(StringComparer.Ordinal);
    private readonly List<ITexture?> _resolved = new();

    // Optional post-process (Fw.IPostProcess): one custom shader stage per embedded shader name,
    // built on first use; names that failed are reported once and then skipped.
    private readonly Dictionary<string, ICustomShaderStage> _postStages = new(StringComparer.Ordinal);
    private readonly HashSet<string> _failedPostStages = new(StringComparer.Ordinal);
    private ICustomShaderStage? _framePost;
    private System.Reflection.MethodInfo? _setUniformVec4;
    private bool _setUniformLookedUp;

    // Optional 3D canvas (Fw.ICanvas3D): one mesh render stage holding the hook's quad, built on
    // first use; a failure is reported once and the 3D path is then skipped (flat output).
    private IMeshRenderStage? _meshStage;
    private IReadOnlyList<Fw.CanvasVertex>? _meshQuad;
    private bool _canvasFailed;
    private bool _canvasLightingFailed;
    private bool _frameCanvas;
    private System.Reflection.MethodInfo? _clearDepth;
    private bool _clearDepthLookedUp;

    private int _captureSteps;
    private int _captureWaitUpdates;
    private int _capturePendingStep = -1;
    private readonly Queue<(int Step, string Dir)> _captureOutstanding = new();
    private readonly object _captureLock = new();

    private YakHost(Fw.LauncherShell shell, Fw.SoundManager sound, string baseDir, LaunchOptions options)
    {
        _shell = shell;
        _sound = sound;
        _baseDir = baseDir;
        _options = options;
    }

    public static void Run(Fw.LauncherShell shell, Fw.SoundManager sound, string baseDir, LaunchOptions options)
    {
        if (options.CaptureDir != null) Directory.CreateDirectory(options.CaptureDir);
        Launcher.Run(new YakHost(shell, sound, baseDir, options));
    }

    public StartupConfig Configure()
    {
        return new StartupConfig
        {
            PreferredGraphicsApi = GraphicsApi.SystemDefault,
            WindowState = DisplayState.Normal,
            WindowPositionX = 100,
            WindowPositionY = 100,
            WindowWidth = WindowWidth,
            WindowHeight = WindowHeight,
            WindowIsResizable = true,
            WindowTitle = WindowTitle,
            SyncToVerticalBlank = true,
            // Yak2D calls Update once per frame with the real elapsed time; the shell's
            // FixedStepClock turns that into each demo's own fixed steps.
            UpdatePeriodType = UpdatePeriod.Variable,
            ProcessFractionalUpdatesBeforeDraw = false,
            FixedOrSmallestUpdateTimeStepInSeconds = 1f / 60f,
            RequireAtleastOneUpdatePerDraw = true,
            FpsCalculationUpdatePeriod = 1.0f,
            TextureFolderRootName = "assets",
            FontFolder = "fonts",
        };
    }

    public void OnStartup() { }

    public bool CreateResources(IServices yak)
    {
        // Called again if Yak2D recreates the device: forget everything that lived on the GPU.
        _sizes.Clear();
        _current = null;
        _assetTextures.Clear();
        _dynamicTextures.Clear();
        _viewport = null;
        _viewportFor = (-1, -1, -1, -1);
        _postStages.Clear();
        _failedPostStages.Clear();
        _framePost = null;
        _meshStage = null;
        _meshQuad = null;
        _canvasFailed = false;
        _canvasLightingFailed = false;
        _frameCanvas = false;

        // BlendState.Alpha: non-premultiplied SrcAlpha / InvSrcAlpha, as XNA's AlphaBlend.
        _drawStage = yak.Stages.CreateDrawStage(true, BlendState.Alpha);
        EnsureSize(yak);
        UpdateViewport(yak);
        return true;
    }

    public bool Update(IServices yak, float timeSinceLastUpdateSeconds)
    {
        if (_options.Capture) return UpdateCapture(yak);

        _input.Refresh(yak.Input);
        var (w, h) = WindowSize(yak);
        _shell.Tick(timeSinceLastUpdateSeconds, _input, w, h);
        _sound.Update();

        if (_shell.FullscreenToggleRequested)
        {
            _fullscreen = !_fullscreen;
            yak.Display.SetDisplayState(_fullscreen ? DisplayState.BorderlessFullScreen : DisplayState.Normal);
            _shell.AcknowledgeFullscreenToggle();
        }

        EnsureSize(yak);
        UpdateViewport(yak);

        // Returning false asks Yak2D to shut down.
        return !_shell.QuitRequested;
    }

    /// <summary>
    /// Records this frame's commands and makes sure every texture they use is on the GPU
    /// (loading needs IServices, which Drawing doesn't get).
    /// </summary>
    public void PreDrawing(IServices yak, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        EnsureSize(yak);
        _recorder.Clear();
        _shell.Draw(_recorder);

        bool point = _shell.CurrentInfo?.Attribute.PointSampling ?? false;
        _resolved.Clear();
        foreach (var cmd in _recorder.Commands)
        {
            _resolved.Add(cmd is Fw.TrianglesCommand { Texture: { } t } ? Resolve(yak, t, point) : null);
        }

        PreparePostProcess(yak);
        PrepareCanvas3D(yak);
    }

    public void Drawing(IDrawing drawing, IFps fps, IInput input, ICoordinateTransforms transforms,
                        float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        if (_drawStage == null || _current == null) return;
        var (vw, vh) = _currentSize;

        var commands = _recorder.Commands;
        int count = Math.Min(commands.Count, _resolved.Count);
        float depth = FirstDepth;
        for (int i = 0; i < count; i++)
        {
            if (depth <= 0f)
            {
                Console.Error.WriteLine($"Draw: {count - i} command(s) dropped this frame; depth counter exhausted.");
                break;
            }

            switch (commands[i])
            {
                case Fw.TrianglesCommand t:
                {
                    var verts = new Vertex2D[t.Vertices.Length];
                    for (int k = 0; k < verts.Length; k++)
                    {
                        var v = t.Vertices[k];
                        verts[k] = new Vertex2D
                        {
                            Position = ToScreen(v.Position, vw, vh),
                            TexCoord0 = v.Uv,
                            TexCoord1 = v.Uv,
                            TexWeighting = 1f,
                            Colour = ToYak(v.Colour),
                        };
                    }
                    var tex = _resolved[i];
                    drawing.Draw(_drawStage, CoordinateSpace.Screen,
                        tex != null ? FillType.Textured : FillType.Coloured,
                        verts, t.Indices, Colour.White, tex!, null!,
                        TextureCoordinateMode.None, TextureCoordinateMode.None, depth, Layer);
                    break;
                }
                case Fw.TextCommand x:
                    drawing.DrawString(_drawStage, CoordinateSpace.Screen, x.Text, ToYak(x.Colour), x.Size,
                        ToScreen(x.Position, vw, vh), ToJustify(x.Align), depth, Layer);
                    break;
            }
            depth -= DepthStep;
        }
    }

    public void Rendering(IRenderQueue queue, IRenderTarget windowRenderTarget)
    {
        var res = _current;
        if (res == null) return;

        queue.ClearColour(res.Target, Colour.Black);
        if (_drawStage != null) queue.Draw(_drawStage, res.Camera, res.Target);

        // Optional post-process: the demo's shader from Target into PostTarget (a separate surface,
        // G2; one texture uniform, so slots 1-3 are null). No hook: nothing queued, Target shown as before.
        var final = res.Target;
        if (_framePost != null && res.PostTarget != null)
        {
            queue.CustomShader(_framePost, res.Target, null, null, null, res.PostTarget);
            final = res.PostTarget;
        }

        // Optional 3D canvas: the finished surface (after any post-process) as the texture of the
        // demo's quad, seen through the 3D camera, into CanvasTarget (never the input), which is then
        // what is captured and shown. Cleared white first, as the original's back buffer
        // (docs/reference/ape2d-canvas/RenderEngine.cs:132). No active hook: nothing queued.
        if (_frameCanvas && _meshStage != null && res.Camera3D != null && res.CanvasTarget != null)
        {
            queue.ClearColour(res.CanvasTarget, Colour.White);
            ClearDepth(queue, res.CanvasTarget);
            queue.MeshRender(_meshStage, res.Camera3D, final, res.CanvasTarget);
            final = res.CanvasTarget;
        }

        // --capture: read the finished virtual surface back; OnSurfaceData gets it later.
        if (res.CaptureStage != null && _capturePendingStep >= 0 && _options.CaptureDir != null)
        {
            queue.CopySurfaceData(res.CaptureStage, final);
            lock (_captureLock) _captureOutstanding.Enqueue((_capturePendingStep, _options.CaptureDir));
            _capturePendingStep = -1;
        }

        // Black bars, then the virtual surface scaled into the centred viewport.
        queue.ClearColour(windowRenderTarget, Colour.Black);
        if (_viewport != null) queue.SetViewport(_viewport);
        queue.Copy(final, windowRenderTarget);
        queue.RemoveViewport();
    }

    public void Shutdown()
    {
        _sound.Dispose();
    }

    public void ProcessMessage(FrameworkMessage msg, IServices yak) { }

    /// <summary>XNA pixels (top-left origin, y down) to Yak2D screen space (centre origin, y up).</summary>
    private static Vector2 ToScreen(Vector2 p, int w, int h) => new(p.X - w / 2f, h / 2f - p.Y);

    private static Colour ToYak(Fw.Colour c) => new(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f);

    private static TextJustify ToJustify(Fw.TextAlign a) => a switch
    {
        Fw.TextAlign.Centre => TextJustify.Centre,
        Fw.TextAlign.Right => TextJustify.Right,
        _ => TextJustify.Left,
    };

    private static (int W, int H) WindowSize(IServices yak)
    {
        int w = (int)yak.Display.WindowResolutionWidth;
        int h = (int)yak.Display.WindowResolutionHeight;
        return w > 0 && h > 0 ? (w, h) : (WindowWidth, WindowHeight);
    }

    /// <summary>Makes (once per distinct size) and selects the render target and camera for the current virtual size.</summary>
    private void EnsureSize(IServices yak)
    {
        var size = _shell.CurrentVirtualSize;
        var key = (size.Width, size.Height);
        if (!_sizes.TryGetValue(key, out var res))
        {
            res = new SizeResources
            {
                Target = yak.Surfaces.CreateRenderTarget((uint)size.Width, (uint)size.Height),
                Camera = yak.Cameras.CreateCamera2D((uint)size.Width, (uint)size.Height, 1f),
            };
            if (_options.Capture)
            {
                // The final bool's meaning isn't in the project's Yak2D facts; false is provisional (BH).
                res.CaptureStage = yak.Stages.CreateSurfaceCopyDataStage((uint)size.Width, (uint)size.Height, OnSurfaceData, false);
            }
            _sizes[key] = res;
        }
        _current = res;
        _currentSize = key;
    }

    private void UpdateViewport(IServices yak)
    {
        var (w, h) = WindowSize(yak);
        var (vw, vh) = _currentSize;
        if ((w, h, vw, vh) == _viewportFor) return;
        _viewportFor = (w, h, vw, vh);

        var r = Fw.Letterbox.Compute(w, h, vw, vh);
        _viewport = r.Width > 0 && r.Height > 0
            ? yak.Stages.CreateViewport((uint)r.X, (uint)r.Y, (uint)r.Width, (uint)r.Height)
            : null;
    }

    /// <summary>
    /// Picks this frame's post-process stage, if the running demo asks for one
    /// (<see cref="Fw.PostProcess.Active"/>): builds the custom shader stage for the embedded shader
    /// on first use (G4: XnaDemos.Shaders.&lt;name&gt;.glsl), makes the same-size post target, and
    /// uploads the demo's params as one vec4 "Params" uniform. No hook: nothing happens and the
    /// frame renders exactly as before. Any failure is logged once per shader name and the frame
    /// renders unprocessed.
    /// </summary>
    private void PreparePostProcess(IServices yak)
    {
        _framePost = null;
        var hook = Fw.PostProcess.Active(_shell.CurrentDemo);
        if (hook == null || _current == null) return;

        string name = hook.ShaderName!;
        if (_failedPostStages.Contains(name)) return;

        var p = hook.Params ?? Array.Empty<float>();
        try
        {
            if (!_postStages.TryGetValue(name, out var stage))
            {
                stage = CreatePostStage(yak, name, p.Length > 0);
                _postStages[name] = stage;
            }

            if (p.Length > 0)
            {
                // At most 4 floats (Fw.PostProcess.MaxParams), zero-padded.
                var values = new Vector4(p[0], p.Length > 1 ? p[1] : 0f,
                    p.Length > 2 ? p[2] : 0f, p.Length > 3 ? p[3] : 0f);
                SetParamsUniform(yak, stage, values);
            }

            var (vw, vh) = _currentSize;
            _current.PostTarget ??= yak.Surfaces.CreateRenderTarget((uint)vw, (uint)vh);
            _framePost = stage;
        }
        catch (Exception ex)
        {
            // Reported once, then the effect is skipped and the demo shows unprocessed.
            var inner = ex is System.Reflection.TargetInvocationException { InnerException: { } ie } ? ie : ex;
            Console.Error.WriteLine($"Post-process shader '{name}' disabled: {inner.Message}");
            _failedPostStages.Add(name);
            _postStages.Remove(name);
            _framePost = null;
        }
    }

    /// <summary>
    /// One texture uniform as in BH (Texture_Texture at binding 0, Sampler_Texture at binding 1, G5),
    /// plus a 16-byte data uniform "Params" (GLSL set 1, binding 0) when the demo has params.
    /// The data member of ShaderUniformType is resolved by name (not confirmed for 1.3.0).
    /// </summary>
    private static ICustomShaderStage CreatePostStage(IServices yak, string name, bool withParams)
    {
        var uniforms = new List<ShaderUniformDescription>
        {
            new ShaderUniformDescription { Name = "Texture", UniformType = ShaderUniformType.Texture, SizeInBytes = 0 },
        };
        if (withParams)
        {
            if (!Enum.TryParse<ShaderUniformType>("Data", ignoreCase: false, out var data) || !Enum.IsDefined(data))
                throw new InvalidOperationException("ShaderUniformType has no 'Data' member for the Params uniform");
            uniforms.Add(new ShaderUniformDescription { Name = "Params", UniformType = data, SizeInBytes = 16 });
        }
        return yak.Stages.CreateCustomShaderStage(name, AssetSourceEnum.Embedded, uniforms.ToArray(),
            BlendState.Override, useSpirvCompile: true);
    }

    /// <summary>
    /// Uploads the vec4 through the stages' generic SetCustomShaderUniformValues&lt;T&gt;(stage, name, T),
    /// found by reflection because its exact 1.3.0 signature isn't in the project's Yak2D facts.
    /// </summary>
    private void SetParamsUniform(IServices yak, ICustomShaderStage stage, Vector4 values)
    {
        object stages = yak.Stages;
        if (!_setUniformLookedUp)
        {
            _setUniformLookedUp = true;
            var type = stages.GetType();
            var candidates = type.GetMethods().Concat(type.GetInterfaces().SelectMany(i => i.GetMethods()));
            var generic = candidates.FirstOrDefault(m =>
                m.Name == "SetCustomShaderUniformValues" && m.IsGenericMethodDefinition &&
                m.GetGenericArguments().Length == 1 && m.GetParameters() is { Length: 3 } ps &&
                ps[0].ParameterType.IsInstanceOfType(stage) && ps[1].ParameterType == typeof(string) &&
                ps[2].ParameterType.IsGenericParameter);
            _setUniformVec4 = generic?.MakeGenericMethod(typeof(Vector4));
        }
        if (_setUniformVec4 == null)
            throw new InvalidOperationException("no generic SetCustomShaderUniformValues(stage, name, value) found on the stages service");
        _setUniformVec4.Invoke(stages, new object[] { stage, "Params", values });
    }

    /// <summary>
    /// Sets up this frame's 3D canvas, if the running demo's hook is active
    /// (<see cref="Fw.Canvas3D.Active"/>): on first use the mesh render stage, its mesh (the hook's
    /// 6 vertices) and lighting that leaves the texel unchanged; per size, the 3D camera (the hook's
    /// FOV / near / far, the target's aspect) and a same-size canvas target; every frame, the camera
    /// view from the hook's pose. No hook: nothing happens and the frame renders exactly as before.
    /// Any failure is logged once and the frame is shown flat from then on.
    /// </summary>
    private void PrepareCanvas3D(IServices yak)
    {
        _frameCanvas = false;
        var hook = Fw.Canvas3D.Active(_shell.CurrentDemo);
        if (hook == null || _current == null || _canvasFailed) return;

        try
        {
            if (_meshStage == null || !ReferenceEquals(_meshQuad, hook.CanvasQuad))
            {
                _meshStage ??= yak.Stages.CreateMeshRenderStage();
                yak.Stages.SetMeshRenderMesh(_meshStage, BuildMesh(hook.CanvasQuad));
                _meshQuad = hook.CanvasQuad;
                SetCanvasLighting(yak, _meshStage);
            }

            var (vw, vh) = _currentSize;
            var pos = hook.CameraPosition;
            var focus = hook.CameraFocus;
            if (_current.Camera3D == null)
                _current.Camera3D = yak.Cameras.CreateCamera3D(pos, focus, Fw.Canvas3D.Up,
                    hook.FieldOfViewRadians, vw / (float)vh, hook.NearPlane, hook.FarPlane);
            else
                yak.Cameras.SetCamera3DView(_current.Camera3D, pos, focus, Fw.Canvas3D.Up);

            _current.CanvasTarget ??= yak.Surfaces.CreateRenderTarget((uint)vw, (uint)vh);
            _frameCanvas = true;
        }
        catch (Exception ex)
        {
            // Reported once, then the 3D canvas is skipped and the demo shows flat.
            var inner = ex is System.Reflection.TargetInvocationException { InnerException: { } ie } ? ie : ex;
            Console.Error.WriteLine($"3D canvas disabled: {inner.Message}");
            _canvasFailed = true;
            _frameCanvas = false;
        }
    }

    /// <summary>
    /// The hook's vertices as Vertex3D. Its members are found by name and type (a Vector3 named
    /// "Position", a Vector3 named "Normal", a Vector2 named "TexCoord"/"TexCoord0"/"Uv" or containing
    /// "Tex"/"Uv") because Vertex3D's 1.3.0 layout isn't in the project's Yak2D facts (unconfirmed).
    /// </summary>
    private static Vertex3D[] BuildMesh(IReadOnlyList<Fw.CanvasVertex> quad)
    {
        var type = typeof(Vertex3D);
        var position = FindVertexMember(type, typeof(Vector3), new[] { "Position" }, new[] { "position" });
        var normal = FindVertexMember(type, typeof(Vector3), new[] { "Normal" }, new[] { "normal" });
        var uv = FindVertexMember(type, typeof(Vector2), new[] { "TexCoord", "TexCoord0", "TexCoords", "Uv", "UV", "TextureCoordinate" },
            new[] { "tex", "uv" });

        var verts = new Vertex3D[quad.Count];
        for (int i = 0; i < quad.Count; i++)
        {
            object boxed = new Vertex3D();
            SetMember(position, boxed, quad[i].Position);
            SetMember(normal, boxed, quad[i].Normal);
            SetMember(uv, boxed, quad[i].Uv);
            verts[i] = (Vertex3D)boxed;
        }
        return verts;
    }

    private static System.Reflection.MemberInfo FindVertexMember(Type type, Type memberType, string[] exact, string[] contains)
    {
        var members = WritableMembers(type).Where(m => MemberType(m) == memberType).ToList();
        foreach (var name in exact)
        {
            var hit = members.FirstOrDefault(m => m.Name == name);
            if (hit != null) return hit;
        }
        var partial = members.FirstOrDefault(m => contains.Any(c => m.Name.Contains(c, StringComparison.OrdinalIgnoreCase)));
        return partial ?? throw new InvalidOperationException(
            $"{type.Name} has no writable {memberType.Name} member named like {string.Join("/", exact)}");
    }

    /// <summary>
    /// Lighting that leaves the canvas texel at its true colour: one white light with ambient
    /// coefficient 1, no specular, and its diffuse attenuated to nothing (a point light far away,
    /// attenuation 1000). The config types come from the parameters of
    /// SetMeshRenderLightingProperties(stage, config) and SetMeshRenderLights(stage, config[]) and
    /// their members are filled by name, because their 1.3.0 fields aren't in the project's Yak2D
    /// facts (every member name used here is unconfirmed). A failure is logged once and the mesh is
    /// drawn with the stage's default lighting.
    /// </summary>
    private void SetCanvasLighting(IServices yak, IMeshRenderStage stage)
    {
        if (_canvasLightingFailed) return;
        try
        {
            object stages = yak.Stages;
            var type = stages.GetType();
            var methods = type.GetMethods().Concat(type.GetInterfaces().SelectMany(i => i.GetMethods())).ToList();

            var props = methods.FirstOrDefault(m => m.Name == "SetMeshRenderLightingProperties" &&
                m.GetParameters() is { Length: 2 } ps && ps[0].ParameterType.IsInstanceOfType(stage))
                ?? throw new InvalidOperationException("no SetMeshRenderLightingProperties(stage, config) on the stages service");
            var lights = methods.FirstOrDefault(m => m.Name == "SetMeshRenderLights" &&
                m.GetParameters() is { Length: 2 } ps && ps[0].ParameterType.IsInstanceOfType(stage) && ps[1].ParameterType.IsArray)
                ?? throw new InvalidOperationException("no SetMeshRenderLights(stage, config[]) on the stages service");

            var propsType = props.GetParameters()[1].ParameterType;
            var propsConfig = Activator.CreateInstance(propsType)
                ?? throw new InvalidOperationException($"cannot create {propsType.Name}");
            FillLightingMembers(propsConfig);

            var lightType = lights.GetParameters()[1].ParameterType.GetElementType()!;
            var light = Activator.CreateInstance(lightType)
                ?? throw new InvalidOperationException($"cannot create {lightType.Name}");
            if (!FillLightingMembers(light).Contains("ambient"))
                throw new InvalidOperationException($"{lightType.Name} has no ambient coefficient member");
            var array = Array.CreateInstance(lightType, 1);
            array.SetValue(light, 0);

            props.Invoke(stages, new[] { stage, propsConfig });
            lights.Invoke(stages, new object[] { stage, array });
        }
        catch (Exception ex)
        {
            var inner = ex is System.Reflection.TargetInvocationException { InnerException: { } ie } ? ie : ex;
            Console.Error.WriteLine($"3D canvas lighting not set (default lighting used): {inner.Message}");
            _canvasLightingFailed = true;
        }
    }

    /// <summary>Fills a lighting config's members by name (see <see cref="SetCanvasLighting"/>); returns the kinds that were set.</summary>
    private static HashSet<string> FillLightingMembers(object config)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var m in WritableMembers(config.GetType()))
        {
            var name = m.Name.ToLowerInvariant();
            var t = MemberType(m);
            object? value = null;
            string? kind = null;

            if (t.IsEnum && name.Contains("type"))
            {
                // A point light, so its diffuse and specular can be attenuated away.
                if (Enum.TryParse(t, "Point", ignoreCase: true, out var point)) { value = point; kind = "type"; }
            }
            else if (name.Contains("ambient") && IsScalar(t)) { value = Scalar(t, 1f); kind = "ambient"; }
            else if (name.Contains("attenuation") && IsScalar(t)) { value = Scalar(t, 1000f); kind = "attenuation"; }
            else if (name.Contains("shininess") && IsScalar(t)) { value = Scalar(t, 1f); kind = "shininess"; }
            else if ((name.Contains("numberofactivelights") || name.Contains("activelights") || name.Contains("numlights") || name.Contains("lightcount")) && IsScalar(t))
            { value = Scalar(t, 1f); kind = "count"; }
            else if (name.Contains("specular") && (name.Contains("colour") || name.Contains("color")))
            { value = ColourValue(t, 0f); kind = "specular"; }
            else if (name.Contains("colour") || name.Contains("color"))
            { value = ColourValue(t, 1f); kind = "colour"; }
            else if (name.Contains("position"))
            {
                // Far away, so the attenuated diffuse is nothing.
                value = t == typeof(Vector3) ? (object)new Vector3(0f, 0f, 1000f)
                      : t == typeof(Vector4) ? (object)new Vector4(0f, 0f, 1000f, 1f) : null;
                kind = "position";
            }

            if (value == null || kind == null) continue;
            SetMember(m, config, value);
            set.Add(kind);
        }
        return set;
    }

    private static bool IsScalar(Type t) => t == typeof(float) || t == typeof(double) || t == typeof(int) || t == typeof(uint);

    private static object Scalar(Type t, float v) => Convert.ChangeType(v, t, System.Globalization.CultureInfo.InvariantCulture);

    private static object? ColourValue(Type t, float v) =>
        t == typeof(Vector3) ? (object)new Vector3(v)
        : t == typeof(Vector4) ? (object)new Vector4(v, v, v, 1f)
        : t == typeof(Colour) ? (object)new Colour(v, v, v, 1f)
        : null;

    private static IEnumerable<System.Reflection.MemberInfo> WritableMembers(Type type)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
        foreach (var f in type.GetFields(flags))
            if (!f.IsInitOnly) yield return f;
        foreach (var p in type.GetProperties(flags))
            if (p.CanWrite && p.GetIndexParameters().Length == 0) yield return p;
    }

    private static Type MemberType(System.Reflection.MemberInfo m) =>
        m is System.Reflection.FieldInfo f ? f.FieldType : ((System.Reflection.PropertyInfo)m).PropertyType;

    /// <summary>Sets a member on a boxed struct or a class instance (the box is updated in place).</summary>
    private static void SetMember(System.Reflection.MemberInfo m, object target, object value)
    {
        if (m is System.Reflection.FieldInfo f) f.SetValue(target, value);
        else ((System.Reflection.PropertyInfo)m).SetValue(target, value);
    }

    /// <summary>
    /// Clears the canvas target's depth before the mesh pass, through IRenderQueue.ClearDepth(target)
    /// found by reflection (not confirmed for 1.3.0; skipped when absent: one quad needs no depth order).
    /// </summary>
    private void ClearDepth(IRenderQueue queue, IRenderTarget target)
    {
        if (!_clearDepthLookedUp)
        {
            _clearDepthLookedUp = true;
            var type = queue.GetType();
            _clearDepth = type.GetMethods().Concat(type.GetInterfaces().SelectMany(i => i.GetMethods()))
                .FirstOrDefault(m => m.Name == "ClearDepth" && !m.IsGenericMethodDefinition &&
                    m.GetParameters() is { Length: 1 } ps && ps[0].ParameterType.IsInstanceOfType(target));
        }
        _clearDepth?.Invoke(queue, new object[] { target });
    }

    /// <summary>
    /// Yak2D texture for a framework texture: asset PNGs load lazily from assets/ (Linear, or Point
    /// if the demo asks; never PointMagLinearMin, G9); dynamic textures are re-uploaded whenever
    /// their Version changes.
    /// </summary>
    private ITexture? Resolve(IServices yak, Fw.ITexture texture, bool point)
    {
        var sampler = point ? SamplerType.Point : SamplerType.Linear;

        if (texture is Fw.IDynamicTexture dyn)
        {
            if (_dynamicTextures.TryGetValue(dyn, out var entry) && entry.Version == dyn.Version && entry.Point == point)
                return entry.Texture;
            // Encoded to PNG so the upload uses the same LoadTexture(stream) call as assets.
            // Provisional: the previous GPU texture is not destroyed (no destroy call is confirmed for 1.3.0).
            using var ms = new MemoryStream(PngEncoder.Encode(dyn.Width, dyn.Height, dyn.Pixels));
            var tex = yak.Surfaces.LoadTexture(ms, sampler, false);
            _dynamicTextures[dyn] = (dyn.Version, point, tex);
            return tex;
        }

        var key = (texture.Name, point);
        if (_assetTextures.TryGetValue(key, out var cached)) return cached;
        if (_failedTextures.Contains(texture.Name)) return null;
        var path = Fw.AssetTextures.PathFor(_baseDir, texture.Name);
        try
        {
            // Plain loader: no flip, no premultiply (Yak2D 1.3.0 loads the right way up, G6).
            using var stream = File.OpenRead(path);
            var loaded = yak.Surfaces.LoadTexture(stream, sampler, false);
            _assetTextures[key] = loaded;
            return loaded;
        }
        catch (Exception ex)
        {
            // Reported once, then drawn untextured; the message names the file.
            Console.Error.WriteLine($"Texture '{texture.Name}' failed to load from {path}: {ex.Message}");
            _failedTextures.Add(texture.Name);
            return null;
        }
    }

    /// <summary>
    /// --capture: ignore real time and run exactly one fixed step per call with no input, mark a
    /// readback every <see cref="CaptureEverySteps"/> steps and at the last step, and exit after
    /// N steps once no readback is outstanding.
    /// </summary>
    private bool UpdateCapture(IServices yak)
    {
        if (_captureSteps < _options.CaptureFrames)
        {
            var (w, h) = WindowSize(yak);
            int ran = _shell.Tick(_shell.CurrentFixedStepSeconds, _idle, w, h);
            _captureSteps += ran;
            if (ran > 0 && (_captureSteps % CaptureEverySteps == 0 || _captureSteps >= _options.CaptureFrames))
                _capturePendingStep = _captureSteps;
        }
        _sound.Update();
        EnsureSize(yak);
        UpdateViewport(yak);

        if (_shell.QuitRequested) return false;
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
        (int Step, string Dir) job;
        lock (_captureLock)
        {
            if (_captureOutstanding.Count == 0) return;
            job = _captureOutstanding.Dequeue();
        }
        int w = (int)data.Width, h = (int)data.Height;
        var rgba = CaptureFiles.ToRgbaBytes(data.Pixels, w, h);
        CaptureFiles.Write(job.Dir, job.Step, w, h, rgba);
    }

    /// <summary>No keys, no buttons, sticks at rest: the --capture input.</summary>
    private sealed class IdleInputSource : Fw.IInputSource
    {
        public bool IsKeyDown(Fw.Key key) => false;
        public bool IsMouseButtonDown(Fw.MouseButton button) => false;
        public Vector2 MousePosition => Vector2.Zero;
        public float MouseWheelTotal => 0f;
        public bool IsPadButtonDown(Fw.PadButton button) => false;
        public Vector2 LeftStick => Vector2.Zero;
        public Vector2 RightStick => Vector2.Zero;
        public float LeftTrigger => 0f;
        public float RightTrigger => 0f;
    }
}
