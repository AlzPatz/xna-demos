using System.Drawing;
using XnaDemos.Demos.DragSim;
using XnaDemos.Demos.DragSim.Physics;
using XnaDemos.Framework;

namespace XnaDemos.Tests.DragSim;

public class DragSimDemoTests
{
    private static readonly Size Virtual = new(800, 600);
    private const float Dt = 1f / 60f;
    private const float AngleTolerance = 1e-5f;

    private sealed class Rig
    {
        public DragSimDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(800, 600, 800, 600);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(1), Virtual));
        }

        public InputFrame Frame() => _tracker.Step(Source, _box, Virtual);

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Demo.Update(Dt, Frame());
        }

        public DrawRecorder Draw()
        {
            var rec = new DrawRecorder();
            Demo.Draw(rec);
            return rec;
        }
    }

    // ---------------------------------------------------------------- (a) registration

    [Fact]
    public void RegisteredWithTheLauncherDetails()
    {
        var demos = DemoRegistry.Discover(typeof(DragSimDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "drag-sim");
        Assert.Equal(typeof(DragSimDemo), info.Type);
        Assert.Equal("Drag Sim", info.Attribute.Title);
        Assert.Equal(DemoSections.Demos, info.Attribute.Section);
        Assert.Equal(50, info.Attribute.Order);
        Assert.Equal(2009, info.Attribute.Year);
        Assert.Equal(800, info.Attribute.Width);
        Assert.Equal(600, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.NotEmpty(info.Attribute.Blurb);
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
    }

    // ---------------------------------------------------------------- (b) needles

    [Theory]
    [InlineData(0f, Math.PI / 3)]
    [InlineData(60f, 2 * Math.PI / 3)]
    [InlineData(240f, 5 * Math.PI / 3)]
    public void SpeedoNeedleMatchesTheOriginal(float mph, double expected)
    {
        float angle = DragGauges.SpeedoNeedleAngle(mph);
        Assert.Equal(expected, angle, AngleTolerance);
        // Game1.cs:273 written inline, with XSpeed * 2.2369362920544f replaced by mph.
        float original = (float)((Math.PI / 3) + ((mph / 240.0f) * ((4.0 * Math.PI) / 3.0)));
        Assert.Equal(original, angle, AngleTolerance);
    }

    [Theory]
    [InlineData(0f, 0.0)]
    [InlineData(3500f, 2 * Math.PI / 3)]
    [InlineData(7000f, 13 * Math.PI / 9)]
    public void RevNeedleMatchesTheOriginal(float rpm, double expected)
    {
        float angle = DragGauges.RevNeedleAngle(rpm);
        Assert.Equal(expected, angle, AngleTolerance);
        // Game1.cs:311-312 written inline.
        float original;
        if (rpm < 1000) original = (((float)(Math.PI / 9.0) / 1000.0f) * rpm);
        else original = (float)((Math.PI / 9.0) + (((rpm - 1000.0f) / 1000.0f) * (Math.PI / 4.5f)));
        Assert.Equal(original, angle, AngleTolerance);
    }

    [Fact]
    public void RevNeedleIsContinuousAt1000Rpm()
    {
        // Both branches of Game1.cs:311-312 give PI/9 at 1000 rpm.
        Assert.Equal(Math.PI / 9, DragGauges.RevNeedleAngle(1000f), AngleTolerance);
        Assert.Equal(Math.PI / 9, DragGauges.RevNeedleAngle(999.999f), 1e-4);
    }

    // ---------------------------------------------------------------- (c) road

    [Fact]
    public void RoadStartsAtTheOriginalOffsets()
    {
        var road = new RoadScroller();
        Assert.Equal(0f, road.Road1X);    // Game1.cs:65
        Assert.Equal(-838f, road.Road2X); // Game1.cs:66
    }

    [Fact]
    public void RoadStaysWithin838OverAMinuteOfFullThrottle()
    {
        var rig = new Rig();
        float start1 = rig.Demo.Road.Road1X;
        float start2 = rig.Demo.Road.Road2X;
        bool moved = false;
        rig.Source.Keys.Add(Key.W);
        for (int i = 0; i < 3600; i++)
        {
            rig.Steps(1);
            Assert.InRange(rig.Demo.Road.Road1X, -838f, 838f);
            Assert.InRange(rig.Demo.Road.Road2X, -838f, 838f);
            moved |= rig.Demo.Road.Road1X != start1 || rig.Demo.Road.Road2X != start2;
        }
        Assert.True(moved, "Road never scrolled.");
        Assert.True(rig.Demo.Road.Road1X != start1 || rig.Demo.Road.Road2X != start2, "Road ended where it started.");
    }

    [Fact]
    public void RoadAdvanceWrapsLikeTheOriginal()
    {
        var road = new RoadScroller();
        road.Advance(100f);
        Assert.Equal(-100f, road.Road1X, 0.001f);
        Assert.Equal(-938f + 1676f, road.Road2X, 0.001f); // below -838 adds 2 x 838 (Game1.cs:239)

        road.Advance((838f * 2f * 7f) + 50f);
        Assert.InRange(road.Road1X, -838f, 838f);
        Assert.InRange(road.Road2X, -838f, 838f);
        Assert.Equal(-150f, road.Road1X, 0.01f);

        road.Advance(-((838f * 2f * 9f) + 400f));
        Assert.InRange(road.Road1X, -838f, 838f);
        Assert.InRange(road.Road2X, -838f, 838f);
        Assert.Equal(250f, road.Road1X, 0.01f);

        road.Reset();
        Assert.Equal(0f, road.Road1X);
        Assert.Equal(-838f, road.Road2X);
    }

    [Fact]
    public void WorldScalerMatchesTheOriginal()
    {
        var rig = new Rig();
        // Game1.cs:124 with the 410 px wheel texture.
        float expected = (float)(((1.0f * 410) / (1.0f * 2.7 * 1.6)) / (2.0f * 0.3448f));
        Assert.Equal(expected, rig.Demo.WorldScaler, 0.0001f);
    }

    // ---------------------------------------------------------------- (d) smoothing

    [Fact]
    public void RevSmootherAveragesTheLastFour()
    {
        var s = new RevSmoother();
        Assert.Equal(4, RevSmoother.NumRevsToStore); // Game1.cs:90
        s.Push(1000f);
        Assert.Equal(1500f, s.Push(2000f), 0.001f);
        s.Push(3000f);
        Assert.Equal(2500f, s.Push(4000f), 0.001f);
        // 5th value replaces the oldest (1000): (8000 + 2000 + 3000 + 4000) / 4
        Assert.Equal(4250f, s.Push(8000f), 0.001f);
        Assert.Equal(4250f, s.Value, 0.001f);
        // 6th replaces 2000: (8000 + 8000 + 3000 + 4000) / 4
        Assert.Equal(5750f, s.Push(8000f), 0.001f);

        s.Clear();
        Assert.Equal(0f, s.Value);
        Assert.Equal(500f, s.Push(500f), 0.001f);
    }

    [Fact]
    public void DemoFeedsTheSmootherOncePerStep()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.W);
        rig.Source.Keys.Add(Key.Space);
        var reference = new RevSmoother();
        for (int i = 0; i < 30; i++)
        {
            rig.Steps(1);
            reference.Push(rig.Demo.Car.Rpm);
            Assert.Equal(reference.Value, rig.Demo.SmoothedRpm, 0.001f);
        }
        Assert.True(rig.Demo.SmoothedRpm > 0f);
    }

    // ---------------------------------------------------------------- (e) keys

    [Fact]
    public void HoldingWGivesFullThrottleAndSpaceFullClutch()
    {
        var rig = new Rig();

        var none = DragControls.Read(rig.Frame());
        Assert.Equal(0f, none.Throttle);
        Assert.Equal(0f, none.Clutch);
        Assert.Equal(0f, none.Brake);
        Assert.False(none.Boost);

        rig.Source.Keys.Add(Key.W);
        Assert.Equal(1f, DragControls.Read(rig.Frame()).Throttle);
        rig.Source.Keys.Clear();

        rig.Source.Keys.Add(Key.Space);
        Assert.Equal(1f, DragControls.Read(rig.Frame()).Clutch);
        rig.Source.Keys.Clear();

        rig.Source.Keys.Add(Key.C);
        Assert.Equal(DragControls.HalfClutch, DragControls.Read(rig.Frame()).Clutch);
        rig.Source.Keys.Clear();

        rig.Source.Keys.Add(Key.Down);
        rig.Source.Keys.Add(Key.B);
        var brakeBoost = DragControls.Read(rig.Frame());
        Assert.Equal(1f, brakeBoost.Brake);
        Assert.True(brakeBoost.Boost);
    }

    [Fact]
    public void PadMapsTriggersStickAndShoulder()
    {
        var rig = new Rig();
        rig.Source.RightTrigger = 0.75f;
        rig.Source.LeftTrigger = 0.25f;
        rig.Source.LeftStick = new System.Numerics.Vector2(0f, -0.6f); // pushed up (framework Y down-positive)
        rig.Source.PadButtons.Add(PadButton.LeftShoulder);
        var input = DragControls.Read(rig.Frame());
        Assert.Equal(0.75f, input.Throttle);
        Assert.Equal(0.25f, input.Brake);
        Assert.Equal(0.6f, input.Clutch, 0.0001f); // Game1.cs:186-188: engagement 1 - Y
        Assert.True(input.Boost);

        rig.Source.LeftStick = new System.Numerics.Vector2(0f, 0.8f);  // pulled down: clutch out
        Assert.Equal(0f, DragControls.Read(rig.Frame()).Clutch);         // Game1.cs:190
    }

    [Fact]
    public void HoldingEGivesOneGearUpEdgePerPress()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.E);
        Assert.True(DragControls.Read(rig.Frame()).GearUp);
        for (int i = 0; i < 5; i++) Assert.False(DragControls.Read(rig.Frame()).GearUp);

        rig.Source.Keys.Remove(Key.E);
        Assert.False(DragControls.Read(rig.Frame()).GearUp);

        rig.Source.Keys.Add(Key.E);
        Assert.True(DragControls.Read(rig.Frame()).GearUp);
        Assert.False(DragControls.Read(rig.Frame()).GearUp);
    }

    [Fact]
    public void GearKeysAndPadButtonsShiftThroughTheDemo()
    {
        var rig = new Rig();
        Assert.Equal(1, rig.Demo.Car.Gear);
        rig.Source.Keys.Add(Key.E);
        rig.Steps(10);
        Assert.Equal(2, rig.Demo.Car.Gear);
        rig.Source.Keys.Clear();
        rig.Steps(1);

        rig.Source.PadButtons.Add(PadButton.B); // Game1.cs:196-203
        rig.Steps(3);
        Assert.Equal(3, rig.Demo.Car.Gear);
        rig.Source.PadButtons.Clear();
        rig.Steps(1);

        rig.Source.Keys.Add(Key.Q);
        rig.Steps(3);
        Assert.Equal(2, rig.Demo.Car.Gear);
        rig.Source.Keys.Clear();
        rig.Steps(1);

        rig.Source.PadButtons.Add(PadButton.A); // Game1.cs:204-211
        rig.Steps(3);
        Assert.Equal(1, rig.Demo.Car.Gear);
    }

    [Fact]
    public void RStartsAgainFromRest()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.W);
        rig.Steps(120);
        Assert.NotEqual(0f, rig.Demo.Car.Speed);
        rig.Source.Keys.Clear();
        rig.Source.Keys.Add(Key.R);
        rig.Steps(1);
        Assert.Equal(0f, rig.Demo.Car.Speed);
        Assert.Equal(0f, rig.Demo.SmoothedRpm);
        Assert.Equal(0f, rig.Demo.Road.Road1X);
        Assert.Equal(-838f, rig.Demo.Road.Road2X);
    }

    // ---------------------------------------------------------------- (f) draw

    private static readonly string[] ReadoutLabels =
    {
        "Max Avaliable Torque : ",      // Game1.cs:323
        "Torque On FlyWheel : ",        // Game1.cs:324
        "Torque Through Clutch : ",     // Game1.cs:332
        "Torque Through Rear Wheels : ",// Game1.cs:333
        "FlyWheel Angular Velocity : ", // Game1.cs:334
        "Clutch Angular Velocity : ",   // Game1.cs:335
        "Rear Wheel Rotating Speed : ", // Game1.cs:339
        "Clutch : ",                    // Game1.cs:340
        "Brake : ",                     // Game1.cs:341
        "XSpeed : ",                    // Game1.cs:343
        "XAcceleration : ",             // Game1.cs:344
    };

    [Fact]
    public void DrawShowsReadoutsRpmAndHelpLine()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.W);
        rig.Steps(60);
        var texts = rig.Draw().Commands.OfType<TextCommand>().ToList();

        var help = Assert.Single(texts, t => t.Text == DragSimDemo.HelpLine);
        Assert.Equal(Colour.White, help.Colour);

        var red = texts.Where(t => t.Colour == Colour.Red).ToList();
        Assert.Equal(ReadoutLabels.Length, red.Count);
        for (int i = 0; i < ReadoutLabels.Length; i++)
        {
            Assert.StartsWith(ReadoutLabels[i], red[i].Text, StringComparison.Ordinal);
            Assert.Equal(10f, red[i].Position.X);
            Assert.Equal(40f + (20f * i), red[i].Position.Y); // Game1.cs:323-344
        }
        Assert.EndsWith("mph/2", red[10].Text, StringComparison.Ordinal);

        var rpm = Assert.Single(texts, t => t.Text.StartsWith("RPM : ", StringComparison.Ordinal));
        Assert.Equal(Colour.White, rpm.Colour);
        Assert.Equal(700f, rpm.Position.X); // Game1.cs:317: viewport width - 100
        Assert.Equal(320f, rpm.Position.Y);

        // The help line sits below the readouts and does not overlap them.
        Assert.True(help.Position.Y >= red[^1].Position.Y + red[^1].Size);

        Assert.All(texts, t => Assert.All(t.Text, c => Assert.InRange(c, ' ', '~')));
    }

    [Fact]
    public void FlywheelReadoutsShowNaAboveMaxRpm()
    {
        // Game1.cs:321, :328-329: n/a when rpm > MaxRPM. Rev past 6000 with the clutch pressed.
        var rig = new Rig();
        rig.Source.Keys.Add(Key.W);
        rig.Source.Keys.Add(Key.Space);
        int guard = 0;
        while (rig.Demo.Car.Rpm <= DragCar.MaxRpm && guard++ < 1200) rig.Steps(1);
        Assert.True(rig.Demo.Car.Rpm > DragCar.MaxRpm, $"rpm {rig.Demo.Car.Rpm} never passed {DragCar.MaxRpm}");
        var red = rig.Draw().Commands.OfType<TextCommand>().Where(t => t.Colour == Colour.Red).Select(t => t.Text).ToList();
        Assert.Equal("Max Avaliable Torque : n/a", red[0]);
        Assert.Equal("Torque On FlyWheel : n/a", red[1]);
    }

    [Fact]
    public void DrawUsesTheSixCarSimTexturesInTheOriginalLayout()
    {
        var rig = new Rig();
        var sprites = rig.Draw().Commands.OfType<TrianglesCommand>().Where(c => c.Texture != null).ToList();
        var names = sprites.Select(c => c.Texture!.Name).ToList();
        // Game1.cs:260-315 order: road x2, front wheel, rear wheel, body, speedo, needle, revs, needle.
        Assert.Equal(new[]
        {
            "CarSim/road", "CarSim/road", "CarSim/wheelcutGreen", "CarSim/wheelcutGreen", "CarSim/vipercutGreen",
            "CarSim/Speedometer", "CarSim/Needle", "CarSim/RevCounter", "CarSim/Needle",
        }, names);

        // Road tiles at (0, 470) and (-838, 470), 838 x 130 (Game1.cs:260-261).
        Assert.Equal(new System.Numerics.Vector2(0, 470), sprites[0].Vertices[0].Position);
        Assert.Equal(new System.Numerics.Vector2(838, 600), sprites[0].Vertices[2].Position);
        Assert.Equal(new System.Numerics.Vector2(-838, 470), sprites[1].Vertices[0].Position);

        // Body: 948 x 213 at 1/1.6 centred on (300, 400) (Game1.cs:269).
        Assert.Equal(new System.Numerics.Vector2((int)(300 - (948 / 1.6 / 2)), (int)(400 - (213 / 1.6 / 2))), sprites[4].Vertices[0].Position);

        // Speedometer top-left at (800 - 275 - 0.8 x 201, 62) (Game1.cs:271).
        Assert.Equal(new System.Numerics.Vector2((int)(800 - 275 - (0.80 * 201)), 62), sprites[5].Vertices[0].Position);

        // Rev counter top-left at (800 - 10 - 0.66 x 401, 10) (Game1.cs:279).
        Assert.Equal(new System.Numerics.Vector2((int)(800 - 10 - (0.66 * 401)), 10), sprites[7].Vertices[0].Position);
    }

    [Fact]
    public void EscapeIsLeftToTheShell()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.Escape);
        rig.Steps(5);
        Assert.False(rig.Demo.WantsExit);
    }
}
