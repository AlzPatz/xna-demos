using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.PhonoJack;
using XnaDemos.Framework;

namespace XnaDemos.Tests.PhonoJack;

/// <summary>
/// Part 4: the level-start 3D canvas swing (ICanvas3D), ported from the Ape2D camera
/// (docs/reference/ape2d-canvas/Camera3D.cs:95-131) and game canvas quad (GameCanvasManager.cs:104-130).
/// Only the plain-C# side is checked here; the host's MeshRender output (orientation, lighting,
/// winding) needs a live capture.
/// </summary>
public class PhonoJackCanvas3DTests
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

        /// <summary>Leaves the title: this step only switches screens (no level update).</summary>
        public void EnterLevel()
        {
            Press(Key.Enter);
            Assert.Equal(PhonoJackScreen.Level, Demo.Screen);
        }
    }

    private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance)
    {
        Assert.True(MathF.Abs(expected.X - actual.X) <= tolerance &&
                    MathF.Abs(expected.Y - actual.Y) <= tolerance &&
                    MathF.Abs(expected.Z - actual.Z) <= tolerance,
            $"expected {expected}, got {actual} (tolerance {tolerance})");
    }

    [Fact]
    public void ConstantsAreTheOriginals()
    {
        // Camera3D.xml:7-8.
        Assert.Equal(new Vector3(0f, 0f, 0f), PhonoJackCanvas3D.StartPosition);
        Assert.Equal(new Vector3(0f, 0f, -100f), PhonoJackCanvas3D.StartFocus);
        Assert.Equal(new Vector3(0.563f, 0.7f, -2.85f), PhonoJackCanvas3D.GamePosition);
        Assert.Equal(new Vector3(11f, 0.7f, -100f), PhonoJackCanvas3D.GameFocus);
        // Camera3D.cs:25-28, :65-69.
        Assert.Equal(MathF.PI / 4f, PhonoJackCanvas3D.ViewAngle);
        Assert.Equal(0.0001f, PhonoJackCanvas3D.NearPlane);
        Assert.Equal(1000f, PhonoJackCanvas3D.FarPlane);
        Assert.Equal(1.0f, PhonoJackCanvas3D.TotalWait);
        Assert.Equal(0.2f, PhonoJackCanvas3D.SpeedScaler);
        Assert.Equal(-MathF.PI / 2f, PhonoJackCanvas3D.StartTimeCount);
        Assert.Equal(0.001454f, PhonoJackCanvas3D.WorldScalingFactor); // GameCanvasManager.cs:110

        // And the demo hands them to the host.
        var demo = new Rig().Demo;
        Assert.Equal(MathF.PI / 4f, demo.FieldOfViewRadians);
        Assert.Equal(0.0001f, demo.NearPlane);
        Assert.Equal(1000f, demo.FarPlane);
    }

    [Fact]
    public void TheTitleIsNever3D()
    {
        var rig = new Rig();
        Assert.False(rig.Demo.Canvas3DActive);
        Assert.Null(Canvas3D.Active(rig.Demo));
        rig.Steps(200);
        Assert.Equal(PhonoJackScreen.Title, rig.Demo.Screen);
        Assert.False(rig.Demo.Canvas3DActive);
        Assert.Null(Canvas3D.Active(rig.Demo));
    }

    [Fact]
    public void LevelEntryIsAtTheStartPoseAndWaitsThroughTheFirst59Steps()
    {
        var rig = new Rig();
        rig.EnterLevel();
        Assert.Same(rig.Demo, Canvas3D.Active(rig.Demo));
        Assert.Equal(PhonoJackCanvas3D.StartPosition, rig.Demo.CameraPosition);
        Assert.Equal(PhonoJackCanvas3D.StartFocus, rig.Demo.CameraFocus);

        // 59 steps of 1/60 s stay inside the 1 s wait (Camera3D.cs:105-106).
        rig.Steps(59);
        Assert.Equal(59, rig.Demo.LevelUpdates);
        Assert.True(rig.Demo.CanvasCamera.JustChangedFocus);
        Assert.Same(rig.Demo, Canvas3D.Active(rig.Demo));
        Assert.Equal(PhonoJackCanvas3D.StartPosition, rig.Demo.CameraPosition);
        Assert.Equal(PhonoJackCanvas3D.StartFocus, rig.Demo.CameraFocus);
    }

    [Fact]
    public void TheMidpointOfTheEaseIsHalfwayBetweenThePoses()
    {
        var cam = new PhonoJackCanvasCamera();
        cam.Step(1.01f); // past the 1 s wait: the wait ends, the pose doesn't move yet (:106-110)
        Assert.False(cam.JustChangedFocus);
        Assert.Equal(PhonoJackCanvas3D.StartPosition, cam.Position);
        Assert.Equal(PhonoJackCanvas3D.StartFocus, cam.Focus);

        cam.Step(0.2f * MathF.PI / 2f); // timecount -PI/2 -> 0 (:114)
        Assert.Equal(0f, cam.TimeCount, 4);
        Assert.Equal(0.5f, cam.ScaleCount, 4);
        AssertNear(new Vector3(0.2815f, 0.35f, -1.425f), cam.Position, 1e-4f);
        AssertNear(new Vector3(5.5f, 0.35f, -100f), cam.Focus, 1e-4f);
        Assert.False(cam.Done);
    }

    [Fact]
    public void EveryEasingStepFollowsTheSineEase()
    {
        var rig = new Rig();
        rig.EnterLevel();
        var cam = rig.Demo.CanvasCamera;
        var moveView = PhonoJackCanvas3D.GamePosition - PhonoJackCanvas3D.StartPosition;
        var moveFocus = PhonoJackCanvas3D.GameFocus - PhonoJackCanvas3D.StartFocus;

        int easing = 0;
        float lastScale = 0f;
        for (int i = 0; i < 200 && !cam.Done; i++)
        {
            rig.Steps(1);
            if (cam.JustChangedFocus) continue;
            easing++;

            float s = (float)((Math.Sin(cam.TimeCount) + 1.0) / 2.0); // Camera3D.cs:117
            Assert.Equal(s, cam.ScaleCount, 6);
            AssertNear(PhonoJackCanvas3D.StartPosition + s * moveView, rig.Demo.CameraPosition, 1e-5f);
            AssertNear(PhonoJackCanvas3D.StartFocus + s * moveFocus, rig.Demo.CameraFocus, 1e-5f);
            Assert.True(cam.ScaleCount >= lastScale, "the ease never moves back");
            Assert.InRange(cam.TimeCount, -MathF.PI / 2f, MathF.PI / 2f);
            lastScale = cam.ScaleCount;
        }

        Assert.True(cam.Done);
        Assert.True(rig.Demo.Canvas3DActive); // the level stays 3D at the game pose
        // 1/60 s per step over PI at dt / 0.2 per step: about 38 easing steps, plus the step that ends the wait.
        Assert.InRange(easing, 30, 45);
    }

    [Fact]
    public void After110LevelStepsTheHookStaysOnAtExactlyTheGamePose()
    {
        var rig = new Rig();
        rig.EnterLevel();
        rig.Steps(110);
        Assert.True(rig.Demo.Canvas3DActive);
        Assert.Same(rig.Demo, Canvas3D.Active(rig.Demo));
        Assert.True(rig.Demo.CanvasCamera.Done);
        Assert.Equal(PhonoJackCanvas3D.GamePosition, rig.Demo.CameraPosition);
        Assert.Equal(PhonoJackCanvas3D.GameFocus, rig.Demo.CameraFocus);
        Assert.Equal(1f, rig.Demo.CanvasCamera.ScaleCount);

        rig.Steps(100);
        Assert.True(rig.Demo.Canvas3DActive);
        Assert.Same(rig.Demo, Canvas3D.Active(rig.Demo));
        Assert.Equal(PhonoJackCanvas3D.GamePosition, rig.Demo.CameraPosition);
        Assert.Equal(PhonoJackCanvas3D.GameFocus, rig.Demo.CameraFocus);
    }

    [Fact]
    public void FinishSwingKeepsTheHookOnAtTheGamePoseAndLoadResetsIt()
    {
        var rig = new Rig();
        rig.EnterLevel();
        Assert.True(rig.Demo.Canvas3DActive);
        rig.Demo.FinishSwing();
        Assert.True(rig.Demo.Canvas3DActive);
        Assert.Same(rig.Demo, Canvas3D.Active(rig.Demo));
        Assert.True(rig.Demo.CanvasCamera.Done);
        Assert.Equal(PhonoJackCanvas3D.GamePosition, rig.Demo.CameraPosition);
        Assert.Equal(PhonoJackCanvas3D.GameFocus, rig.Demo.CameraFocus);

        rig.Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
            new FakeSound(), new Random(1), Virtual));
        // Press leaves Enter down in the tracker's last frame; one title step with Enter released
        // lets the next press register as a new edge (WasPressed).
        rig.Steps(1);
        Assert.Equal(PhonoJackScreen.Title, rig.Demo.Screen);
        rig.EnterLevel();
        Assert.True(rig.Demo.Canvas3DActive);
        Assert.Equal(PhonoJackCanvas3D.StartPosition, rig.Demo.CameraPosition);
    }

    [Fact]
    public void TheQuadIsTheOriginalTiltedGameCanvasInIndexOrder()
    {
        // GameCanvasManager.cs:110-130 at 1280x720: half sizes 1280 * 0.001454 / 2 = 0.93056 and
        // 720 * 0.001454 / 2 = 0.52344, offset +0.7, left z -4.2, right z -4.
        var tl = new CanvasVertex(new Vector3(-0.23056f, 1.22344f, -4.2f), new Vector3(0, 0, -1), new Vector2(0, 0));
        var tr = new CanvasVertex(new Vector3(1.63056f, 1.22344f, -4f), new Vector3(0, 0, -1), new Vector2(1, 0));
        var bl = new CanvasVertex(new Vector3(-0.23056f, 0.17656f, -4.2f), new Vector3(0, 0, -1), new Vector2(0, 1));
        var br = new CanvasVertex(new Vector3(1.63056f, 0.17656f, -4f), new Vector3(0, 0, -1), new Vector2(1, 1));
        // Indices 0,1,2 / 0,3,1 over [0]=TL, [1]=BR, [2]=BL, [3]=TR (BaseCanvasManager.cs:97-102).
        var expected = new[] { tl, br, bl, tl, tr, br };

        foreach (var quad in new[] { PhonoJackCanvas3D.Quad(1280, 720), new Rig().Demo.CanvasQuad.ToArray() })
        {
            Assert.Equal(6, quad.Length);
            for (int i = 0; i < 6; i++)
            {
                AssertNear(expected[i].Position, quad[i].Position, 1e-5f);
                Assert.Equal(expected[i].Normal, quad[i].Normal);
                Assert.Equal(expected[i].Uv, quad[i].Uv);
            }
        }
    }

    [Fact]
    public void LevelDrawingIsTheSameWithOrWithoutTheSwing()
    {
        var rig = new Rig();
        rig.EnterLevel();
        rig.Steps(1);
        Assert.True(rig.Demo.Canvas3DActive);

        var swung = new DrawRecorder();
        rig.Demo.Draw(swung);
        rig.Demo.FinishSwing();
        Assert.True(rig.Demo.Canvas3DActive);
        var plain = new DrawRecorder();
        rig.Demo.Draw(plain);

        var a = swung.Commands.OfType<TrianglesCommand>().ToArray();
        var b = plain.Commands.OfType<TrianglesCommand>().ToArray();
        Assert.NotEmpty(a);
        Assert.Equal(b.Length, a.Length);
        Assert.Equal(swung.Commands.Count, plain.Commands.Count);
        for (int i = 0; i < a.Length; i++)
        {
            Assert.Equal(b[i].Texture?.Name, a[i].Texture?.Name);
            Assert.Equal(b[i].Vertices.Length, a[i].Vertices.Length);
            for (int k = 0; k < a[i].Vertices.Length; k++)
                Assert.Equal(b[i].Vertices[k], a[i].Vertices[k]); // position, uv and colour, exactly
            Assert.Equal(b[i].Indices, a[i].Indices);
        }
    }

    [Fact]
    public void ActiveIsNullWithoutAnActiveHook()
    {
        Assert.Null(Canvas3D.Active(null));
        Assert.Null(Canvas3D.Active(new NoHookDemo()));
        Assert.Null(Canvas3D.Active(new HookDemo { On = false }));
        var on = new HookDemo { On = true };
        Assert.Same(on, Canvas3D.Active(on));
        Assert.Equal(Vector3.UnitY, Canvas3D.Up); // XNA Vector3.Up (Camera3D.cs:85, :129)
    }

    [Fact]
    public void EveryDiscoveredDemoExceptPhonoJackHasNoCanvasHook()
    {
        var infos = DemoRegistry.Discover(typeof(PhonoJackDemo).Assembly);
        var phono = Assert.Single(infos, i => i.Id == "phonojack");
        Assert.True(typeof(ICanvas3D).IsAssignableFrom(phono.Type));
        foreach (var info in infos.Where(i => i.Id != "phonojack"))
            Assert.False(typeof(ICanvas3D).IsAssignableFrom(info.Type), $"{info.Id} implements ICanvas3D");
    }

    private sealed class NoHookDemo : IDemo
    {
        public void Load(DemoContext ctx) { }
        public void Update(float dt, InputFrame input) { }
        public void Draw(IDraw2D d) { }
        public bool WantsExit => false;
        public void Unload() { }
    }

    private sealed class HookDemo : IDemo, ICanvas3D
    {
        public bool On { get; set; }
        public bool Canvas3DActive => On;
        public Vector3 CameraPosition => Vector3.Zero;
        public Vector3 CameraFocus => -Vector3.UnitZ;
        public IReadOnlyList<CanvasVertex> CanvasQuad => Array.Empty<CanvasVertex>();
        public float FieldOfViewRadians => 1f;
        public float NearPlane => 0.1f;
        public float FarPlane => 10f;
        public void Load(DemoContext ctx) { }
        public void Update(float dt, InputFrame input) { }
        public void Draw(IDraw2D d) { }
        public bool WantsExit => false;
        public void Unload() { }
    }
}
