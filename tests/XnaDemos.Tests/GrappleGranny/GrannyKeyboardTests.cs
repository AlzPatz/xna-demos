using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.GrappleGranny;
using XnaDemos.Framework;

namespace XnaDemos.Tests.GrappleGranny;

public class GrannyKeyboardTests
{
    private const float Dt = 1f / 30f;
    private static readonly Size Virtual = new(800, 480);

    private sealed class Driver
    {
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(800, 480, 800, 480);

        public GrappleGrannyDemo Demo { get; } = new();
        public FakeInputSource Src { get; } = new();

        public Driver()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(1), Virtual));
        }

        public void Step() => Demo.Update(Dt, _tracker.Step(Src, _box, Virtual));

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Step();
        }

        public void Tap(Key key)
        {
            Src.Keys.Add(key);
            Step();
            Src.Keys.Remove(key);
            Step();
        }

        /// <summary>Splash, then the menu.</summary>
        public void ToMenu()
        {
            Steps(160);
            Assert.Equal(ProgramState.Menu, Demo.ProgramState);
        }

        /// <summary>Menu, PLAY, and the first Launch step (which places Granny).</summary>
        public void ToLaunch()
        {
            ToMenu();
            Tap(Key.D1);
            Assert.Equal(GameState.Launch, Demo.GameState);
            Assert.NotNull(Demo.Granny);
        }
    }

    // ---- Pure logic ----

    [Fact]
    public void LaunchAimTurnsAtNinetyDegreesPerSecondAndWraps()
    {
        Assert.Equal(45f, GrannyKeyboard.LaunchStartDeg);
        Assert.Equal(54f, GrannyKeyboard.StepLaunchAngle(45f, +1, 0.1f), 0.0001f);
        Assert.Equal(36f, GrannyKeyboard.StepLaunchAngle(45f, -1, 0.1f), 0.0001f);
        Assert.Equal(45f, GrannyKeyboard.StepLaunchAngle(45f, 0, 0.1f));
        Assert.Equal(350f, GrannyKeyboard.StepLaunchAngle(5f, -1, 1f / 6f), 0.001f);
        Assert.Equal(10f, GrannyKeyboard.StepLaunchAngle(355f, +1, 1f / 6f), 0.001f);

        var up = GrannyKeyboard.Direction(45f);
        Assert.True(up.X > 0 && up.Y < 0); // up-right on a Y-down screen
    }

    [Fact]
    public void PullDistanceMovesAtTwoHundredPerSecondAndClamps()
    {
        float max = GrappleGrannyDemo.MaxLauncherDistance;
        Assert.Equal(120f, GrannyKeyboard.LaunchStartDistance);
        Assert.Equal(140f, GrannyKeyboard.StepLaunchDistance(120f, +1, 0.1f, max), 0.0001f);
        Assert.Equal(100f, GrannyKeyboard.StepLaunchDistance(120f, -1, 0.1f, max), 0.0001f);
        Assert.Equal(max, GrannyKeyboard.StepLaunchDistance(190f, +1, 1f, max));
        Assert.Equal(0f, GrannyKeyboard.StepLaunchDistance(10f, -1, 1f, max));
    }

    [Theory]
    [InlineData(45f, 120f)]
    [InlineData(135f, 200f)]
    [InlineData(300f, 37.5f)]
    [InlineData(0f, 0f)]
    public void KeyboardLaunchIsTheEquivalentMouseDrag(float deg, float distance)
    {
        var initial = new Vector2(123, 321);
        var (end, unit, d) = GrannyKeyboard.KeyboardLaunch(initial, deg, distance);
        // The drag runs from the start back along the launch direction (a slingshot pull).
        Assert.Equal(distance, (initial - end).Length(), 0.001f);
        var mouse = GrannyKeyboard.DragLaunch(initial, end);
        Assert.Equal(mouse.Unit, unit);
        Assert.Equal(mouse.Distance, d);
        if (distance > 0)
        {
            var dir = GrannyKeyboard.Direction(deg);
            Assert.Equal(dir.X, unit.X, 0.0001f);
            Assert.Equal(dir.Y, unit.Y, 0.0001f);
        }
        else
        {
            Assert.Equal(Vector2.Zero, unit);
        }
    }

    [Fact]
    public void GrappleDirectionFacesTheHorizontalVelocity()
    {
        float c = (float)Math.Cos(Math.PI / 3), s = (float)Math.Sin(Math.PI / 3);
        var right = GrannyKeyboard.GrappleDirection(3f);
        Assert.Equal(c, right.X, 0.0001f);
        Assert.Equal(-s, right.Y, 0.0001f);
        var left = GrannyKeyboard.GrappleDirection(-0.5f);
        Assert.Equal(-c, left.X, 0.0001f);
        Assert.Equal(-s, left.Y, 0.0001f);
        Assert.Equal(right, GrannyKeyboard.GrappleDirection(0f));
    }

    [Fact]
    public void GrappleTargetIsSixHundredOutInScreenSpace()
    {
        var pos = new Vector2(100, 400);
        var fixedCam = GrannyKeyboard.GrappleTarget(pos, 1f, followCamera: false);
        Assert.Equal(600f, (fixedCam - pos).Length(), 0.01f);
        Assert.Equal(pos + GrannyKeyboard.GrappleDirection(1f) * 600f, fixedCam);

        // Follow camera: Granny is drawn at the screen centre, which GrapplingHook aims from.
        var follow = GrannyKeyboard.GrappleTarget(pos, -1f, followCamera: true);
        Assert.Equal(new Vector2(400, 240) + GrannyKeyboard.GrappleDirection(-1f) * 600f, follow);
    }

    // ---- In the demo ----

    [Fact]
    public void MenuKeysStartEachScheme()
    {
        var a = new Driver();
        a.ToMenu();
        a.Tap(Key.D1);
        Assert.Equal(ProgramState.Game, a.Demo.ProgramState);
        Assert.Equal(ControlScheme.Play, a.Demo.Scheme);

        var b = new Driver();
        b.ToMenu();
        b.Tap(Key.Enter);
        Assert.Equal(ProgramState.Game, b.Demo.ProgramState);
        Assert.Equal(ControlScheme.Play, b.Demo.Scheme);

        var c = new Driver();
        c.ToMenu();
        c.Tap(Key.D2);
        Assert.Equal(ProgramState.Game, c.Demo.ProgramState);
        Assert.Equal(ControlScheme.NewControls, c.Demo.Scheme);
    }

    [Fact]
    public void MenuStripNamesTheKeys()
    {
        var d = new Driver();
        d.ToMenu();
        Assert.All(GrappleGrannyDemo.KeysLine, ch => Assert.InRange(ch, ' ', '~'));
        foreach (var word in new[] { "1/Enter", "PLAY", "2 NEW CONTROLS" })
            Assert.Contains(word, GrappleGrannyDemo.KeysLine);
        var rec = new DrawRecorder();
        d.Demo.Draw(rec);
        Assert.Contains(rec.Commands.OfType<TextCommand>(), t => t.Text == GrappleGrannyDemo.KeysLine && t.Colour.A == 255);

        // It fades with the rest of the strip.
        for (int i = 0; i < 12 * 30; i++) d.Step();
        rec = new DrawRecorder();
        d.Demo.Draw(rec);
        Assert.DoesNotContain(rec.Commands.OfType<TextCommand>(), t => t.Text == GrappleGrannyDemo.KeysLine);
    }

    [Fact]
    public void KeysAimThePullAndSpaceFires()
    {
        var d = new Driver();
        d.ToLaunch();
        var granny = d.Demo.Granny!;
        Assert.False(d.Demo.KeyboardLaunchActive);

        d.Src.Keys.Add(Key.A);       // 15 steps at 30 Hz = 0.5 s = 45 degrees anticlockwise
        d.Steps(15);
        d.Src.Keys.Remove(Key.A);
        Assert.True(d.Demo.KeyboardLaunchActive);
        Assert.Equal(90f, d.Demo.KeyboardLaunchDeg, 0.01f);

        d.Src.Keys.Add(Key.Down);    // 0.3 s = -60 px
        d.Steps(9);
        d.Src.Keys.Remove(Key.Down);
        Assert.Equal(60f, d.Demo.KeyboardLaunchDistance, 0.01f);

        d.Src.Keys.Add(Key.W);       // long hold clamps at the max
        d.Steps(60);
        d.Src.Keys.Remove(Key.W);
        Assert.Equal(GrappleGrannyDemo.MaxLauncherDistance, d.Demo.KeyboardLaunchDistance);

        // The launcher holds what a mouse drag from Granny of that direction and length would.
        Assert.Equal(granny.Position, d.Demo.LauncherInitialPosition);
        var expected = GrannyKeyboard.DragLaunch(d.Demo.LauncherInitialPosition, d.Demo.LauncherEndPosition);
        Assert.Equal(expected.Unit, d.Demo.LaunchUnitVector);
        Assert.Equal(expected.Distance, d.Demo.LauncherDistance);
        Assert.Equal(0f, d.Demo.LaunchUnitVector.X, 0.0001f);
        Assert.Equal(-1f, d.Demo.LaunchUnitVector.Y, 0.0001f);

        // The launcher crosses show while aiming.
        var rec = new DrawRecorder();
        d.Demo.Draw(rec);
        Assert.Equal(3, rec.Commands.OfType<TrianglesCommand>().Count(c => c.Texture?.Name == "GrappleGranny/cross"));

        d.Src.Keys.Add(Key.Space);
        d.Step();
        Assert.Equal(GameState.Playing, d.Demo.GameState);
        var v = d.Demo.Granny!.Velocity;
        Assert.Equal(0f, v.X, 0.001f);
        Assert.Equal(-GrappleGrannyDemo.MaxLauncherDistance * GrappleGrannyDemo.LaunchMultiple / Granny.DistanceScaler, v.Y, 0.001f);

        // The Space that fired is not a parachute while it stays down; a fresh press is.
        d.Step();
        Assert.Equal(GrannyState.Freefall, d.Demo.Granny!.State);
        d.Src.Keys.Remove(Key.Space);
        d.Step();
        d.Src.Keys.Add(Key.Space);
        d.Step();
        Assert.Equal(GrannyState.Parachute, d.Demo.Granny!.State);
    }

    [Fact]
    public void KeyboardLaunchMatchesTheEquivalentMouseDrag()
    {
        // Keyboard: default aim (45 degrees, 120 px), Enter fires.
        var k = new Driver();
        k.ToLaunch();
        var start = k.Demo.Granny!.Position;
        k.Src.Keys.Add(Key.Enter);
        k.Step();
        Assert.Equal(GameState.Playing, k.Demo.GameState);
        var kv = k.Demo.Granny!.Velocity;

        // Mouse: press on Granny, drag 120 px down-left, release.
        var m = new Driver();
        m.ToLaunch();
        var dir = GrannyKeyboard.Direction(45f);
        m.Src.MousePosition = start;
        m.Src.MouseButtons.Add(MouseButton.Left);
        m.Step();
        m.Src.MousePosition = start - dir * 120f;
        m.Step();
        m.Src.MouseButtons.Remove(MouseButton.Left);
        m.Step();
        Assert.Equal(GameState.Playing, m.Demo.GameState);
        var mv = m.Demo.Granny!.Velocity;

        Assert.True(kv.X > 0 && kv.Y < 0);
        Assert.Equal(mv.X, kv.X, 0.001f);
        Assert.Equal(mv.Y, kv.Y, 0.001f);
    }

    private static bool BoxClear(LevelMask mask, int cx, int cy, int r)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if (x < 0 || y < 0 || x >= 800 || y >= 480 || mask.Classify(x, y) != MaskClass.Clear) return false;
        return true;
    }

    [Fact]
    public void WGrapplesAlongTheKeyboardAimAndReleaseLetsGo()
    {
        var d = new Driver();
        // Find a level spot where the keyboard aim from Granny hits something grappleable.
        Vector2? found = null;
        int level = 0;
        for (int l = 0; l < d.Demo.Levels.Length && found == null; l++)
        {
            var mask = d.Demo.Levels[l].Mask;
            for (int y = 200; y < 470 && found == null; y += 10)
            for (int x = 30; x < 770 && found == null; x += 10)
            {
                var p = new Vector2(x, y);
                if (!BoxClear(mask, x, y, 12)) continue;
                var hook = new GrapplingHook(p, p, GrannyKeyboard.GrappleTarget(p, 0f, false), mask, false);
                if (!hook.Failed) { found = p; level = l; }
            }
        }
        Assert.NotNull(found);

        d.Demo.PlaceGranny(level, found!.Value);
        d.Src.Keys.Add(Key.W);
        d.Step();
        Assert.Equal(GrannyState.Grapple, d.Demo.Granny!.State);
        Assert.True(d.Demo.Granny.IsGrappling);
        d.Step();
        Assert.True(d.Demo.Granny.IsGrappling);   // held: still on the rope

        // G outranks it.
        d.Src.Keys.Add(Key.G);
        d.Step();
        Assert.True(d.Demo.Granny.Alive && !d.Demo.Granny.ReachedEndOfLevel, "Granny should still be in play");
        Assert.Equal(GrannyState.Glide, d.Demo.Granny.State);
        d.Src.Keys.Remove(Key.G);

        d.Src.Keys.Remove(Key.W);
        d.Step();
        Assert.False(d.Demo.Granny.IsGrappling);
        Assert.Equal(GrannyState.Freefall, d.Demo.Granny.State);
    }

    [Fact]
    public void WGrappleMissFailsLikeAMouseMiss()
    {
        var d = new Driver();
        // Up and to the right from the top-right corner is off screen at once.
        d.Demo.PlaceGranny(0, new Vector2(790, 12));
        d.Src.Keys.Add(Key.Up);
        d.Step();
        Assert.False(d.Demo.Granny!.IsGrappling);
        Assert.Equal(GrannyState.Freefall, d.Demo.Granny.State);
        Assert.Null(d.Demo.Granny.Grapple);
    }
}
