using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.Toys.DemoDash;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Toys;

public class DemoDashTests
{
    private static readonly Size Virtual = new(800, 600);
    private const float Dt = 1f / 60f;

    private sealed class Rig
    {
        public DemoDashDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(800, 600, 800, 600);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(1), Virtual));
        }

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Demo.Update(Dt, _tracker.Step(Source, _box, Virtual));
        }

        public void Click(MouseButton button, Vector2 at)
        {
            Source.MousePosition = at;
            Source.MouseButtons.Add(button);
            Steps(1);
            Source.MouseButtons.Remove(button);
            Steps(1);
        }

        public void Tap(Key key)
        {
            Source.Keys.Add(key);
            Steps(1);
            Source.Keys.Remove(key);
            Steps(1);
        }

        public DrawRecorder Draw()
        {
            var rec = new DrawRecorder();
            Demo.Draw(rec);
            return rec;
        }
    }

    [Fact]
    public void PortedConstantsMatchTheOriginal()
    {
        Assert.Equal(20, DemoDashDemo.NumPoints);     // Game1.cs:44
        Assert.Equal(20, DemoDashDemo.NumTails);      // Game1.cs:36
        Assert.Equal(0.04f, DemoDashDemo.JumpSpeed);  // Game1.cs:62
        Assert.Equal(300.0f, DashPath.BezLength);     // Game1.cs:72
        Assert.Equal(0, (int)DashMovement.Curve);     // Game1.cs:39
        Assert.Equal(1, (int)DashMovement.Dash);      // Game1.cs:40

        var demo = new DemoDashDemo();
        Assert.True(demo.TailsOn);                    // Game1.cs:37
        Assert.Equal(DashMovement.Curve, demo.Mode);  // Game1.cs:42
        Assert.False(demo.Moving);
    }

    [Fact]
    public void A4_BezierMatchesTheOriginalFormulaAtZeroHalfAndOne()
    {
        var p0 = new Vector2(100, 100);
        var p2 = new Vector2(300, 100);

        // Game1.cs:181-186: A=200, B=0, C=200 -> (100 + 100 - 300*0, 100 + 0 + 300*1).
        var ctrl = DashPath.ControlPoint(p0, p2);
        Assert.Equal(new Vector2(200, 400), ctrl);

        // Game1.cs:204-210.
        Assert.Equal(new Vector2(100, 100), DashPath.Quadratic(p0, ctrl, p2, 0f));
        Assert.Equal(new Vector2(200, 250), DashPath.Quadratic(p0, ctrl, p2, 0.5f));
        Assert.Equal(new Vector2(300, 100), DashPath.Quadratic(p0, ctrl, p2, 1f));

        // Game1.cs:202.
        Assert.Equal(0f, DashPath.CurveEase(0f), 1e-6f);
        Assert.Equal(0.5f, DashPath.CurveEase(0.5f), 1e-6f);
        Assert.Equal(1f, DashPath.CurveEase(1f), 1e-6f);

        // The curve itself through the eased t at x = 0, 0.5, 1.
        Assert.Equal(new Vector2(200, 250), DashPath.Quadratic(p0, ctrl, p2, DashPath.CurveEase(0.5f)));
    }

    [Fact]
    public void A4_DashInputFollowsTheOriginalPathEveryStep()
    {
        var rig = new Rig();
        var p0 = new Vector2(100, 100);
        var p2 = new Vector2(300, 200);
        rig.Click(MouseButton.Left, p0);
        rig.Click(MouseButton.Left, p2);
        Assert.Equal(2, rig.Demo.NumPointsStored);
        rig.Tap(Key.Enter);
        Assert.Equal(DashMovement.Dash, rig.Demo.Mode);

        rig.Source.MouseButtons.Add(MouseButton.Middle);
        rig.Steps(1);
        rig.Source.MouseButtons.Remove(MouseButton.Middle);

        // Game1.cs:214-216 written out here: t = cos(-PI/2 + PI/2 * x), man = p0 + (A, B) * t,
        // with x stepped by 0.04f in float as at Game1.cs:219-220.
        float a = p2.X - p0.X, b = p2.Y - p0.Y;
        float x = 0.0f;
        int steps = 0;
        while (true)
        {
            float t = (float)Math.Cos((-Math.PI / 2.0f) + ((Math.PI / 2.0f) * x));
            var expected = new Vector2(p0.X + (a * t), p0.Y + (b * t));
            Assert.Equal(expected, rig.Demo.ManPosition);
            steps++;

            x += 0.04f;
            if (x > 1.0f)
            {
                Assert.False(rig.Demo.Moving, $"still moving after the last hop (step {steps})");
                break;
            }
            Assert.True(rig.Demo.Moving, $"stopped early at step {steps}");
            Assert.True(steps < 1000, "never finished");
            rig.Steps(1);
        }

        // It finished at the target end of the hop.
        Assert.Equal(p2.X, rig.Demo.ManPosition.X, 0.5f);
        Assert.Equal(p2.Y, rig.Demo.ManPosition.Y, 0.5f);
    }

    [Fact]
    public void CurveModeFollowsTheBezier()
    {
        var rig = new Rig();
        var p0 = new Vector2(100, 100);
        var p2 = new Vector2(300, 100);
        rig.Click(MouseButton.Left, p0);
        rig.Click(MouseButton.Left, p2);
        rig.Source.MouseButtons.Add(MouseButton.Middle);
        rig.Steps(1);
        rig.Source.MouseButtons.Remove(MouseButton.Middle);

        var ctrl = DashPath.ControlPoint(p0, p2);
        float x = 0.0f;
        while (rig.Demo.Moving)
        {
            Assert.Equal(DashPath.Quadratic(p0, ctrl, p2, DashPath.CurveEase(x)), rig.Demo.ManPosition);
            x += 0.04f;
            rig.Steps(1);
        }
        // The last drawn point is at x = 0.96 or 1.0 depending on float rounding of the 0.04f sum:
        // CurveEase(0.96) = 0.996, so 100 + 200 * 0.996 = 299.2 at worst.
        Assert.Equal(p2.X, rig.Demo.ManPosition.X, 1.0f);
    }

    [Fact]
    public void GAlsoStartsTheMove()
    {
        var rig = new Rig();
        rig.Click(MouseButton.Left, new Vector2(100, 100));
        rig.Click(MouseButton.Left, new Vector2(300, 200));
        rig.Source.Keys.Add(Key.G);
        rig.Steps(1);
        Assert.True(rig.Demo.Moving);
        Assert.Equal(new Vector2(100, 100), rig.Demo.ManPosition);
    }

    [Fact]
    public void GoNeedsTwoTargets()
    {
        var rig = new Rig();
        rig.Click(MouseButton.Left, new Vector2(100, 100));
        rig.Click(MouseButton.Middle, new Vector2(100, 100));
        Assert.False(rig.Demo.Moving);
    }

    [Fact]
    public void WhileMovingClicksAndKeysAreIgnored()
    {
        var rig = new Rig();
        rig.Click(MouseButton.Left, new Vector2(100, 100));
        rig.Click(MouseButton.Left, new Vector2(700, 500));
        rig.Click(MouseButton.Middle, new Vector2(400, 300));
        Assert.True(rig.Demo.Moving);

        rig.Click(MouseButton.Left, new Vector2(400, 300));
        Assert.Equal(2, rig.Demo.NumPointsStored);
        rig.Click(MouseButton.Right, new Vector2(400, 300));
        Assert.Equal(2, rig.Demo.NumPointsStored);
        rig.Tap(Key.Enter);
        Assert.Equal(DashMovement.Curve, rig.Demo.Mode);
        rig.Tap(Key.Space);
        Assert.True(rig.Demo.TailsOn);
        Assert.True(rig.Demo.Moving);
    }

    [Fact]
    public void RightClearsSpaceTogglesTrailAndPointsWrapAtTwenty()
    {
        var rig = new Rig();
        for (int i = 0; i < 22; i++) rig.Click(MouseButton.Left, new Vector2(10 + i * 30, 50));
        Assert.Equal(20, rig.Demo.NumPointsStored);
        rig.Tap(Key.Space);
        Assert.False(rig.Demo.TailsOn);
        rig.Click(MouseButton.Right, new Vector2(0, 0));
        Assert.Equal(0, rig.Demo.NumPointsStored);
    }

    [Fact]
    public void DrawsTargetsTrailManAndOneControlsLine()
    {
        var rig = new Rig();
        rig.Click(MouseButton.Left, new Vector2(100, 100));
        rig.Click(MouseButton.Left, new Vector2(300, 200));

        var idle = rig.Draw();
        var idleTris = idle.Commands.OfType<TrianglesCommand>().ToList();
        Assert.Equal(2, idleTris.Count(c => c.Texture?.Name == "DemoDash/target"));
        Assert.DoesNotContain(idleTris, c => c.Texture?.Name == "DemoDash/man");
        // Targets drawn with their top-left on the point (Game1.cs:269).
        Assert.Equal(new Vector2(100, 100), idleTris.First(c => c.Texture?.Name == "DemoDash/target").Vertices[0].Position);

        rig.Click(MouseButton.Middle, new Vector2(400, 300));
        var moving = rig.Draw();
        var tris = moving.Commands.OfType<TrianglesCommand>().ToList();
        var bg = Assert.IsType<TrianglesCommand>(moving.Commands[0]);
        Assert.Null(bg.Texture);
        Assert.Equal(Colour.CornflowerBlue, bg.Vertices[0].Colour);

        // 10 ghost tails (i = 9..0) and the man, all at half size and centred (Game1.cs:272-280).
        var men = tris.Where(c => c.Texture?.Name == "DemoDash/man").ToList();
        Assert.Equal(11, men.Count);
        var man = men[^1];
        float w = man.Vertices[1].Position.X - man.Vertices[0].Position.X;
        float h = man.Vertices[3].Position.Y - man.Vertices[0].Position.Y;
        Assert.Equal(221 * 0.5f, w, 0.001f);
        Assert.Equal(335 * 0.5f, h, 0.001f);
        var centre = (man.Vertices[0].Position + man.Vertices[2].Position) / 2f;
        Assert.Equal(rig.Demo.ManPosition.X, centre.X, 0.001f);
        Assert.Equal(rig.Demo.ManPosition.Y, centre.Y, 0.001f);
        Assert.All(tris.Where(c => c.Texture != null), c => Assert.StartsWith("DemoDash/", c.Texture!.Name));

        var text = Assert.Single(moving.Commands.OfType<TextCommand>());
        Assert.Equal(DemoDashDemo.ControlsLine, text.Text);
        Assert.All(text.Text, ch => Assert.InRange(ch, ' ', '~'));
        Assert.True(text.Position.Y > 600 - 40, "controls line is at the bottom");
    }
}
