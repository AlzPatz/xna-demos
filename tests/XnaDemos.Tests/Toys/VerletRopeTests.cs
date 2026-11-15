using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.Toys.VerletRope;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Toys;

public class VerletRopeTests
{
    private static readonly Size Virtual = new(480, 800);
    private const float Dt = 1f / 30f;

    private sealed class Rig
    {
        public VerletRopeDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(480, 800, 480, 800);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(1), Virtual));
        }

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Demo.Update(Dt, _tracker.Step(Source, _box, Virtual));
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
        Assert.Equal(50, Rope.NumSegments);                          // Rope.cs:11
        Assert.Equal(100, Rope.NumConstraintRelaxationIterations);   // Rope.cs:12
        Assert.Equal(2, Rope.NumVerletSteps);                        // Rope.cs:14
        Assert.Equal(4.5f, Rope.DisBetweenSegments);                 // Rope.cs:16
        Assert.Equal(1.0f, Rope.MassRopeSegment);                    // Rope.cs:19
        Assert.Equal(7.0f, Rope.MassEnd);                            // Rope.cs:20
        Assert.Equal(240f, Rope.PinX);                               // Rope.cs:62
        Assert.Equal(400f, Rope.PinY);                               // Rope.cs:63
        Assert.Equal(75.0f, Segment.Gravity);                        // Rope.cs:137
    }

    [Fact]
    public void NewRopeStartsAtRestAlongTheStartSlope()
    {
        var rope = new Rope();
        Assert.Equal(240f, rope.Segments[0].XCurrent);
        Assert.Equal(400f, rope.Segments[0].YCurrent);
        foreach (var s in rope.Segments)
        {
            Assert.Equal(s.XCurrent, s.XLast);
            Assert.Equal(s.YCurrent, s.YLast);
        }
        // Down and to the left, as set up at Rope.cs:31-32.
        Assert.True(rope.End.XCurrent < 240f);
        Assert.True(rope.End.YCurrent > 400f);
    }

    [Fact]
    public void A2_AfterFiveSecondsWithNoInputTheRopeHangsUnstretched()
    {
        var rig = new Rig();
        rig.Steps(150); // 5 s at 30 Hz

        var segs = rig.Demo.Rope.Segments;
        Assert.Equal(240f, segs[0].XCurrent);
        Assert.Equal(400f, segs[0].YCurrent);

        // Provisional horizontal tolerance (not yet measured): the ball starts 183.5 px below the
        // pin (Rope.cs:32, i=49) and the swing cannot lift it higher than that. A rope at the full
        // 105% length allowed below (231.5 px) reaches sqrt(231.5^2 - 183.5^2) = 141.1 px sideways
        // at that height; the unstretched start reach is 122.3 px (220.5 px at slope 2:3).
        const float maxSideways = 142f;
        for (int i = 1; i < Rope.NumSegments; i++)
        {
            Assert.True(segs[i].YCurrent > 400f, $"node {i} at y={segs[i].YCurrent} is not below the pin");
            Assert.True(MathF.Abs(segs[i].XCurrent - 240f) <= maxSideways, $"node {i} at x={segs[i].XCurrent} is too far sideways");
        }

        // Only stretch is checked: the original constraint is one-sided (Rope.cs:81), so a slack
        // segment is legal. 105% of rest is the ticket's tolerance.
        for (int i = 1; i < Rope.NumSegments; i++)
        {
            float len = Vector2.Distance(new Vector2(segs[i].XCurrent, segs[i].YCurrent),
                                         new Vector2(segs[i - 1].XCurrent, segs[i - 1].YCurrent));
            Assert.True(len <= Rope.DisBetweenSegments * 1.05f, $"segment {i} is {len} px long");
        }
    }

    [Fact]
    public void HeldLeftMouseMovesTheBallBeforeTheSteps()
    {
        var rig = new Rig();
        var mouse = new Vector2(300, 500);
        rig.Source.MousePosition = mouse;
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(1);

        // Game1.cs:95-106: the end node is put at the touch point, then 2 x (Verlet step + constraints).
        var reference = new Rope();
        reference.End.XCurrent = mouse.X;
        reference.End.YCurrent = mouse.Y;
        for (int j = 0; j < Rope.NumVerletSteps; j++)
        {
            reference.VerletIntegrationStep(Dt);
            reference.SatisfyConstraints();
        }

        for (int i = 0; i < Rope.NumSegments; i++)
        {
            Assert.Equal(reference.Segments[i].XCurrent, rig.Demo.Rope.Segments[i].XCurrent);
            Assert.Equal(reference.Segments[i].YCurrent, rig.Demo.Rope.Segments[i].YCurrent);
        }

        // Without the button the same mouse position does nothing: the ball stays near where it hung.
        // (With it, the original's Verlet step carries the jump on as velocity, so the ball is not
        // left exactly on the mouse; the reference above is the exact check.)
        var idle = new Rig();
        idle.Source.MousePosition = mouse;
        idle.Steps(1);
        var held = new Vector2(rig.Demo.Rope.End.XCurrent, rig.Demo.Rope.End.YCurrent);
        var free = new Vector2(idle.Demo.Rope.End.XCurrent, idle.Demo.Rope.End.YCurrent);
        var start = new Rope().End;
        Assert.True(Vector2.Distance(free, new Vector2(start.XCurrent, start.YCurrent)) < 1f, $"free ball moved to {free}");
        Assert.True(Vector2.Distance(held, free) > 50f, $"held ball {held}, free ball {free}");
    }

    [Fact]
    public void DrawsRopePiecesBallAndOneControlsLine()
    {
        var rig = new Rig();
        rig.Steps(3);
        var rec = rig.Draw();

        var first = Assert.IsType<TrianglesCommand>(rec.Commands[0]);
        Assert.Null(first.Texture);
        Assert.Equal(Colour.CornflowerBlue, first.Vertices[0].Colour);
        Assert.Equal(new Vector2(480, 800), first.Vertices[2].Position);

        var tris = rec.Commands.OfType<TrianglesCommand>().ToList();
        Assert.Equal(49, tris.Count(c => c.Texture?.Name == "VerletRope/ropepiece"));
        var ball = Assert.Single(tris, c => c.Texture?.Name == "VerletRope/circle");
        Assert.All(tris.Where(c => c.Texture != null), c => Assert.StartsWith("VerletRope/", c.Texture!.Name));

        // Ball top-left at (x-12.5, y-12.5) (Game1.cs:127).
        var end = rig.Demo.Rope.End;
        Assert.Equal(end.XCurrent - 12.5f, ball.Vertices[0].Position.X, 0.001f);
        Assert.Equal(end.YCurrent - 12.5f, ball.Vertices[0].Position.Y, 0.001f);

        var text = Assert.Single(rec.Commands.OfType<TextCommand>());
        Assert.Equal(VerletRopeDemo.ControlsLine, text.Text);
        Assert.All(text.Text, c => Assert.InRange(c, ' ', '~'));
        Assert.True(text.Position.Y > 800 - 40, "controls line is at the bottom");
    }
}
