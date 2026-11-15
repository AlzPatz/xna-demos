using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.PhonoJack;
using XnaDemos.Framework;

namespace XnaDemos.Tests.PhonoJack;

/// <summary>
/// Part 4: the post-process key table (keys 1-7, 0 off), the registry-wide "no hook, no effect"
/// rule, the embedded shader names, and the 2D-faked level-start swing. Pixels are not checked
/// here: the shaders are unproven until a live --demo phonojack --capture (G4).
/// </summary>
public class PhonoJackPostProcessTests
{
    private static readonly Size Virtual = new(1280, 720);
    private const float Dt = 1f / 60f;

    private sealed class Rig
    {
        public PhonoJackDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1280, 720, 1280, 720);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(1), Virtual));
        }

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Demo.Update(Dt, _tracker.Step(Source, _box, Virtual));
        }

        public void Press(Key key)
        {
            Source.Keys.Add(key);
            Steps(1);
            Source.Keys.Remove(key);
        }
    }

    public static TheoryData<Key, string> KeyTable() => new()
    {
        { Key.D1, "PhonoJackTextured" },
        { Key.D2, "PhonoJackNegative" },
        { Key.D3, "PhonoJackGrayScale" },
        { Key.D4, "PhonoJackBlurred" },
        { Key.D5, "PhonoJackMovingWavy" },
        { Key.D6, "PhonoJackSpotLight" },
        { Key.D7, "PhonoJackTest" },
    };

    [Theory]
    [MemberData(nameof(KeyTable))]
    public void EachNumberKeySelectsItsShader(Key key, string expected)
    {
        Assert.Equal(expected, PhonoJackShaders.ByKey[key]);

        var rig = new Rig();
        rig.Press(key);
        Assert.Equal(expected, rig.Demo.ShaderName);
        Assert.Same(rig.Demo, PostProcess.Active(rig.Demo));
        Assert.Equal(4, rig.Demo.Params.Length);

        // Also in the level.
        var level = new Rig();
        level.Press(Key.Enter);
        level.Press(key);
        Assert.Equal(PhonoJackScreen.Level, level.Demo.Screen);
        Assert.Equal(expected, level.Demo.ShaderName);
    }

    [Fact]
    public void TheTableIsExactlyKeys1To7AndAllListsTheSameNames()
    {
        Assert.Equal(new[] { Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7 },
            PhonoJackShaders.ByKey.Keys.OrderBy(k => k).ToArray());
        Assert.False(PhonoJackShaders.ByKey.ContainsKey(Key.D0));
        Assert.Equal(PhonoJackShaders.ByKey.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToArray(), PhonoJackShaders.All.ToArray());
        Assert.Equal(7, PhonoJackShaders.All.Distinct().Count());
    }

    [Fact]
    public void ZeroClearsThePostProcessAndAFreshLoadHasNone()
    {
        var rig = new Rig();
        Assert.Null(rig.Demo.ShaderName);
        Assert.Null(PostProcess.Active(rig.Demo));

        rig.Press(Key.D6);
        Assert.NotNull(PostProcess.Active(rig.Demo));
        rig.Press(Key.D0);
        Assert.Null(rig.Demo.ShaderName);
        Assert.Null(PostProcess.Active(rig.Demo));

        // Load resets a selected effect.
        rig.Press(Key.D2);
        rig.Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
            new FakeSound(), new Random(1), Virtual));
        Assert.Null(rig.Demo.ShaderName);
        Assert.Null(PostProcess.Active(rig.Demo));
    }

    [Fact]
    public void ParamsAreTimerMsAndMouseUv()
    {
        var rig = new Rig();
        rig.Source.MousePosition = new Vector2(640, 180);
        rig.Steps(60);
        var p = rig.Demo.Params;
        Assert.Equal(4, p.Length);
        Assert.Equal(1000f, p[0], 1); // 60 steps of 1/60 s, summed in ms
        Assert.Equal(0.5f, p[1], 5);
        Assert.Equal(0.25f, p[2], 5);
        Assert.Equal(0f, p[3]);
    }

    [Fact]
    public void ActiveIsNullForANonHookDemoAndForANullDemo()
    {
        Assert.Null(PostProcess.Active(null));
        Assert.Null(PostProcess.Active(new NoHookDemo()));
        Assert.Null(PostProcess.Active(new HookDemo { ShaderName = null }));
        var on = new HookDemo { ShaderName = "X" };
        Assert.Same(on, PostProcess.Active(on));
    }

    [Fact]
    public void EveryDiscoveredDemoExceptPhonoJackReportsNoPostProcess()
    {
        var infos = DemoRegistry.Discover(typeof(PhonoJackDemo).Assembly);
        var phono = Assert.Single(infos, i => i.Id == "phonojack");
        Assert.True(typeof(IPostProcess).IsAssignableFrom(phono.Type));

        var others = infos.Where(i => i.Id != "phonojack").ToList();
        Assert.NotEmpty(others);
        foreach (var info in others)
        {
            var demo = (IDemo)Activator.CreateInstance(info.Type)!;
            Assert.True(PostProcess.Active(demo) == null, $"{info.Id} reports a post-process");
        }
    }

    [Fact]
    public void EveryTableShaderIsEmbeddedUnderItsLogicalName()
    {
        var names = typeof(PhonoJackDemo).Assembly.GetManifestResourceNames();
        foreach (var shader in PhonoJackShaders.All)
            Assert.Contains("XnaDemos.Shaders." + shader + ".glsl", names);

        // And the resource is the GLSL 450 source with the shared bindings (G5).
        foreach (var shader in PhonoJackShaders.All)
        {
            using var stream = typeof(PhonoJackDemo).Assembly.GetManifestResourceStream("XnaDemos.Shaders." + shader + ".glsl");
            Assert.NotNull(stream);
            var text = new StreamReader(stream!).ReadToEnd();
            Assert.StartsWith("#version 450", text);
            Assert.Contains("layout(set = 0, binding = 0) uniform texture2D Texture_Texture;", text);
            Assert.Contains("layout(set = 0, binding = 1) uniform sampler Sampler_Texture;", text);
            Assert.Contains("layout(set = 1, binding = 0) uniform Params { vec4 P; };", text);
        }
    }

    [Fact]
    public void SpotLightFlipsVOnBottomUpBackends()
    {
        using var stream = typeof(PhonoJackDemo).Assembly.GetManifestResourceStream("XnaDemos.Shaders.PhonoJackSpotLight.glsl");
        var text = new StreamReader(stream!).ReadToEnd();
        Assert.Contains("#if YAK2D_TEXTURE_ROWS_BOTTOM_UP", text); // G6
    }

    [Fact]
    public void SwingStartsAwayFromIdentityAndEndsExactlyThere()
    {
        Assert.NotEqual(Matrix3x2.Identity, PhonoJackSwing.Transform(0f));
        Assert.NotEqual(Matrix3x2.Identity, PhonoJackSwing.Transform(0.5f));
        Assert.Equal(Matrix3x2.Identity, PhonoJackSwing.Transform(1f));
        Assert.Equal(Matrix3x2.Identity, PhonoJackSwing.Transform(2f));

        // The pivot stays put and the start view is shrunk inside the screen.
        var t0 = PhonoJackSwing.Transform(0f);
        var centre = Vector2.Transform(new Vector2(640, 360), t0);
        Assert.Equal(640f, centre.X, 3);
        Assert.Equal(360f, centre.Y, 3);
        var corner = Vector2.Transform(Vector2.Zero, t0);
        Assert.InRange(corner.X, 0f, 640f);
    }

    [Fact]
    public void DemoSwingIsIdentityOnTheTitleAndSettlesAfterItsSteps()
    {
        var rig = new Rig();
        Assert.Equal(Matrix3x2.Identity, rig.Demo.SwingTransform);
        rig.Steps(30);
        Assert.Equal(Matrix3x2.Identity, rig.Demo.SwingTransform); // the title doesn't swing

        rig.Press(Key.Enter);
        Assert.Equal(PhonoJackScreen.Level, rig.Demo.Screen);
        Assert.NotEqual(Matrix3x2.Identity, rig.Demo.SwingTransform);

        rig.Steps(PhonoJackSwing.Steps - 1);
        Assert.NotEqual(Matrix3x2.Identity, rig.Demo.SwingTransform);
        rig.Steps(1);
        Assert.Equal(Matrix3x2.Identity, rig.Demo.SwingTransform);
        rig.Steps(100);
        Assert.Equal(Matrix3x2.Identity, rig.Demo.SwingTransform);
    }

    [Fact]
    public void LevelDrawingGoesThroughTheSwing()
    {
        var rig = new Rig();
        rig.Press(Key.Enter);

        var swung = new DrawRecorder();
        rig.Demo.Draw(swung);
        rig.Demo.FinishSwing();
        var plain = new DrawRecorder();
        rig.Demo.Draw(plain);

        var a = swung.Commands.OfType<TrianglesCommand>().ToArray();
        var b = plain.Commands.OfType<TrianglesCommand>().ToArray();
        Assert.Equal(b.Length, a.Length);
        var swing = PhonoJackSwing.Transform(0f);
        for (int i = 0; i < a.Length; i++)
        {
            var expected = Vector2.Transform(b[i].Vertices[0].Position, swing);
            Assert.Equal(expected.X, a[i].Vertices[0].Position.X, 2);
            Assert.Equal(expected.Y, a[i].Vertices[0].Position.Y, 2);
        }
    }

    private sealed class NoHookDemo : IDemo
    {
        public void Load(DemoContext ctx) { }
        public void Update(float dt, InputFrame input) { }
        public void Draw(IDraw2D d) { }
        public bool WantsExit => false;
        public void Unload() { }
    }

    private sealed class HookDemo : IDemo, IPostProcess
    {
        public string? ShaderName { get; set; }
        public float[] Params { get; } = new float[4];
        public void Load(DemoContext ctx) { }
        public void Update(float dt, InputFrame input) { }
        public void Draw(IDraw2D d) { }
        public bool WantsExit => false;
        public void Unload() { }
    }
}
