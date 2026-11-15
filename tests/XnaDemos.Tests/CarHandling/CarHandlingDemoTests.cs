using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.CarHandling;
using XnaDemos.Demos.CarHandling.Model;
using XnaDemos.Framework;

namespace XnaDemos.Tests.CarHandling;

public class CarHandlingDemoTests
{
    private static readonly Size Virtual = new(1600, 900);
    private const float Dt = 1f / 60f;

    private sealed class Rig : IDisposable
    {
        public CarHandlingDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1600, 900, 1600, 900);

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

        public void Dispose() => Demo.Unload();
    }

    [Fact]
    public void RegisteredWithTheLauncherDetails()
    {
        var demos = DemoRegistry.Discover(typeof(CarHandlingDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "car-handling");
        Assert.Equal(typeof(CarHandlingDemo), info.Type);
        Assert.Equal("Car Handling", info.Attribute.Title);
        Assert.Equal(DemoSections.Demos, info.Attribute.Section);
        Assert.Equal(60, info.Attribute.Order);
        Assert.Equal(2012, info.Attribute.Year);   // legacy/CarPhysicsFarseer/README.md:1
        Assert.Equal(1600, info.Attribute.Width);  // Config.cs:31
        Assert.Equal(900, info.Attribute.Height);  // Config.cs:32
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.NotEmpty(info.Attribute.Blurb);
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
    }

    [Fact]
    public void HoldingUpDrivesTheCar()
    {
        using var rig = new Rig();
        Vector2 start = rig.Demo.World!.Body.Position;
        Assert.Equal(CarHandlingDemo.InitialZoom, rig.Demo.Zoom); // Config.cs:42
        rig.Source.Keys.Add(Key.Up);
        rig.Steps(120);
        Assert.True(Vector2.Distance(start, rig.Demo.World.Body.Position) > 0.5f,
            $"car at {rig.Demo.World.Body.Position}, started at {start}");
        // The camera follows the car (Game1.cs:344).
        Assert.Equal(rig.Demo.World.PositionPixels, rig.Demo.Focus);
    }

    [Fact]
    public void KeysAndPadMapAsTheOriginal()
    {
        using var rig = new Rig();

        var none = CarHandlingDemo.ReadInput(rig.Frame());
        Assert.Equal(new CarInput(0f, 0f, 0f, 1f, false, false, false), none); // Game1.cs:462: clutch engaged

        rig.Source.Keys.UnionWith(new[] { Key.W, Key.S, Key.A, Key.LeftShift, Key.R });
        var keys = CarHandlingDemo.ReadInput(rig.Frame());
        Assert.Equal(1f, keys.Throttle);
        Assert.Equal(1f, keys.Brake);
        Assert.Equal(-1f, keys.Steering);
        Assert.Equal(0f, keys.Clutch);
        Assert.True(keys.Reverse);
        rig.Source.Keys.Clear();

        rig.Source.RightTrigger = 0.75f;
        rig.Source.LeftTrigger = 0.25f;
        rig.Source.LeftStick = new Vector2(0.4f, 0f);
        rig.Source.RightStick = new Vector2(0f, -0.6f); // pushed up (Y down-positive)
        rig.Source.PadButtons.Add(PadButton.Start);
        var pad = CarHandlingDemo.ReadInput(rig.Frame());
        Assert.Equal(0.75f, pad.Throttle);
        Assert.Equal(0.25f, pad.Brake);
        Assert.Equal(0.4f, pad.Steering);
        Assert.Equal(0.4f, pad.Clutch, 1e-6f); // 1 - 0.6, Game1.cs:457-462
        Assert.True(pad.Reverse);              // Game1.cs:458

        rig.Source.RightStick = new Vector2(0f, 0.8f); // pulled down: clamped to 0, clutch 1
        Assert.Equal(1f, CarHandlingDemo.ReadInput(rig.Frame()).Clutch);
        rig.Source.PadButtons.Add(PadButton.LeftStick); // Game1.cs:460-461
        Assert.Equal(0f, CarHandlingDemo.ReadInput(rig.Frame()).Clutch);
    }

    [Fact]
    public void GearButtonsAreEdges()
    {
        using var rig = new Rig();
        rig.Source.Keys.Add(Key.E);
        Assert.True(CarHandlingDemo.ReadInput(rig.Frame()).ShiftUp);
        Assert.False(CarHandlingDemo.ReadInput(rig.Frame()).ShiftUp);
        rig.Source.Keys.Clear();
        rig.Source.PadButtons.Add(PadButton.A); // Game1.cs:467
        Assert.True(CarHandlingDemo.ReadInput(rig.Frame()).ShiftDown);
        Assert.False(CarHandlingDemo.ReadInput(rig.Frame()).ShiftDown);
    }

    [Fact]
    public void PadYAndXZoomWithinLimits()
    {
        using var rig = new Rig();
        rig.Source.PadButtons.Add(PadButton.Y);
        rig.Steps(1);
        Assert.Equal(CarHandlingDemo.InitialZoom + 0.03f, rig.Demo.Zoom, 1e-5f); // Game1.cs:487
        rig.Steps(300);
        Assert.Equal(5f, rig.Demo.Zoom); // Game1.cs:488
        rig.Source.PadButtons.Clear();
        rig.Source.PadButtons.Add(PadButton.X);
        rig.Steps(300);
        Assert.Equal(0.5f, rig.Demo.Zoom); // Game1.cs:495
    }

    [Fact]
    public void DrawRecordsTrackCarAndFourWheels()
    {
        using var rig = new Rig();
        rig.Source.Keys.Add(Key.Up);
        rig.Source.Keys.Add(Key.Left);
        rig.Steps(30);
        var rec = new DrawRecorder();
        rig.Demo.Draw(rec);
        var tris = rec.Commands.OfType<TrianglesCommand>().ToList();
        Assert.NotEmpty(tris);
        var names = tris.Where(t => t.Texture != null).Select(t => t.Texture!.Name).ToList();
        // Each wheel draws its load circle first (Game1.cs:543-560), then the HUD panel
        // (Game1.cs:687-690); no shift light without a gear press.
        Assert.Equal(new[]
        {
            "CarPhysicsFarseer/track_texture_texture", "CarPhysicsFarseer/F1_90x240",
            "CarPhysicsFarseer/circle", "CarPhysicsFarseer/BlackWheel",
            "CarPhysicsFarseer/circle", "CarPhysicsFarseer/BlackWheel",
            "CarPhysicsFarseer/circle", "CarPhysicsFarseer/BlackWheel",
            "CarPhysicsFarseer/circle", "CarPhysicsFarseer/BlackWheel",
            "CarPhysicsFarseer/HUD_flat",
        }, names);
        Assert.True(rig.Demo.World!.Model.SteerAngle < 0f);
    }

    [Fact]
    public void UnloadDisposesTheWorld()
    {
        var rig = new Rig();
        rig.Steps(5);
        rig.Demo.Unload();
        Assert.Null(rig.Demo.World);
        rig.Demo.Unload(); // twice is harmless
    }
}
