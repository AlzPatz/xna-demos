using System.Drawing;
using XnaDemos.Demos.CarHandling;
using XnaDemos.Demos.CarHandling.Model;
using XnaDemos.Framework;

namespace XnaDemos.Tests.CarHandling;

public class CarHudAndSoundTests
{
    private static readonly Size Virtual = new(1600, 900);
    private const float Dt = 1f / 60f;

    private sealed class Rig : IDisposable
    {
        public CarHandlingDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        public FakeSound Sound { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1600, 900, 1600, 900);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                Sound, new Random(1), Virtual));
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

        public void Dispose() => Demo.Unload();
    }

    private static List<string> TextureNames(DrawRecorder rec) =>
        rec.Commands.OfType<TrianglesCommand>().Where(t => t.Texture != null).Select(t => t.Texture!.Name).ToList();

    // 2^(-1 + 2 * (rpm - 1000) / 19000), Game1.cs:311-313: 0.5, 2^(-1/19) = 0.9642, 2^(17/19) = 1.8595.
    [Theory]
    [InlineData(1000f, 0.5f)]
    [InlineData(10000f, 0.964f)]
    [InlineData(19000f, 1.86f)]
    public void PitchRatioMatchesTheOriginalFormula(float rpm, float expected)
    {
        Assert.Equal(expected, EngineSound.PitchRatio(rpm), 0.01f);
    }

    [Fact]
    public void PitchClampsAtTwoOctavesAboveTheBottom()
    {
        // f is clamped at 2 (Game1.cs:312): ratio 2^(-1 + 2) = 2 at and above 20000 rpm.
        Assert.Equal(2f, EngineSound.PitchRatio(20000f), 1e-5f);
        Assert.Equal(2f, EngineSound.PitchRatio(40000f), 1e-5f);
    }

    [Theory]
    [InlineData(5000f, CarHud.RpmBand.Yellow, false)]  // 0.26 of max: below 0.5, obj_CarHUD.cs:43
    [InlineData(12000f, CarHud.RpmBand.Orange, false)] // 0.63: below 0.9, obj_CarHUD.cs:45
    [InlineData(18000f, CarHud.RpmBand.Red, true)]     // 0.95: above 0.9, obj_CarHUD.cs:35, 47
    public void RpmBandsAndRedTextMatchTheOriginalThresholds(float rpm, CarHud.RpmBand band, bool red)
    {
        Assert.Equal(band, CarHud.BandFor(rpm));
        Assert.Equal(red, CarHud.RpmTextRed(rpm));
    }

    [Fact]
    public void ShiftLightIsLitForExactlyTenSteps()
    {
        var hud = new CarHud();
        hud.Step(true, false);
        int lit = hud.Lit ? 1 : 0;
        Assert.True(hud.Up);
        for (int i = 0; i < 20; i++)
        {
            hud.Step(false, false);
            if (hud.Lit) lit++;
        }
        Assert.Equal(CarHud.ShiftLightFrames, lit); // obj_CarHUD.cs:15
        Assert.Equal(10, lit);
        Assert.False(hud.Lit);

        hud.Step(false, true);
        Assert.True(hud.Lit);
        Assert.False(hud.Up); // Shift_Down, obj_CarHUD.cs:63-67
    }

    [Fact]
    public void GearKeyFlashesTheShiftLightInTheDemo()
    {
        using var rig = new Rig();
        rig.Source.Keys.Add(Key.E);
        rig.Steps(1);
        rig.Source.Keys.Clear();
        Assert.True(rig.Demo.Hud.Lit);
        Assert.True(rig.Demo.Hud.Up);
        Assert.Contains("CarPhysicsFarseer/Shift_Up", TextureNames(rig.Draw()));

        rig.Steps(9);
        Assert.True(rig.Demo.Hud.Lit);
        rig.Steps(1);
        Assert.False(rig.Demo.Hud.Lit);
        var names = TextureNames(rig.Draw());
        Assert.DoesNotContain("CarPhysicsFarseer/Shift_Up", names);
        Assert.DoesNotContain("CarPhysicsFarseer/Shift_Down", names);

        rig.Source.Keys.Add(Key.Q);
        rig.Steps(1);
        Assert.True(rig.Demo.Hud.Lit);
        Assert.False(rig.Demo.Hud.Up);
        Assert.Contains("CarPhysicsFarseer/Shift_Down", TextureNames(rig.Draw()));
    }

    [Fact]
    public void EngineSoundLoopsFollowsTheRevsAndStops()
    {
        var rig = new Rig();
        Assert.Contains("Load engine CarPhysicsFarseer/engine.wav True", rig.Sound.Calls);
        Assert.Contains("Play engine", rig.Sound.Calls);

        const int n = 30;
        int before = rig.Sound.Calls.Count(c => c.StartsWith("SetPitch engine ", StringComparison.Ordinal));
        rig.Source.Keys.Add(Key.Up);
        rig.Steps(n);
        var pitches = rig.Sound.Calls.Where(c => c.StartsWith("SetPitch engine ", StringComparison.Ordinal)).ToList();
        Assert.Equal(n, pitches.Count - before);
        // Same interpolation (and culture) as FakeSound.SetPitch.
        Assert.Equal($"SetPitch engine {EngineSound.PitchRatio(rig.Demo.World!.Model.Rpm)}", pitches[^1]);
        // The pitch set at load is the original's Pitch -1 (Game1.cs:220), ratio 0.5.
        Assert.Equal($"SetPitch engine {EngineSound.PitchRatio(CarModel.EngineRpmStart)}", pitches[0]);

        rig.Demo.Unload();
        Assert.Equal("Stop engine", rig.Sound.Calls[^1]);
    }

    [Fact]
    public void F2TogglesTheWheelLoadCircles()
    {
        using var rig = new Rig();
        Assert.True(rig.Demo.DiagnosticsVisible); // Game1.cs:46
        Assert.Equal(4, TextureNames(rig.Draw()).Count(n => n == "CarPhysicsFarseer/circle"));

        rig.Source.Keys.Add(Key.F2);
        rig.Steps(1);
        Assert.Equal(0, TextureNames(rig.Draw()).Count(n => n == "CarPhysicsFarseer/circle"));

        rig.Source.Keys.Clear();
        rig.Steps(1);
        rig.Source.Keys.Add(Key.F2);
        rig.Steps(1);
        Assert.Equal(4, TextureNames(rig.Draw()).Count(n => n == "CarPhysicsFarseer/circle"));
    }

    [Fact]
    public void WheelLoadCirclesAreRedAndScaledByLoad()
    {
        using var rig = new Rig();
        var circles = rig.Draw().Commands.OfType<TrianglesCommand>()
            .Where(t => t.Texture?.Name == "CarPhysicsFarseer/circle").ToList();
        Assert.Equal(4, circles.Count);
        CarHandlingDemo demo = rig.Demo;
        // At rest every load is 620 * 9.81 / 4 N (Car.cs:383-389), so a 50 px circle (Game1.cs:549)
        // at scale load / 6000 (Game1.cs:545), times the camera zoom.
        float expectedPx = 50f * demo.World!.Model.WheelLoad[0] / 6000f * demo.Zoom;
        foreach (var c in circles)
        {
            Assert.All(c.Vertices, v => Assert.Equal(Colour.Red, v.Colour));
            Assert.Equal(expectedPx, c.Vertices[1].Position.X - c.Vertices[0].Position.X, 0.01f);
        }
    }

    [Fact]
    public void HudDrawsPanelAndTextInScreenSpace()
    {
        using var rig = new Rig();
        var rec = rig.Draw();
        var texts = rec.Commands.OfType<TextCommand>().ToList();
        var strings = texts.Select(t => t.Text).ToList();
        Assert.Contains("1000", strings);  // rpm, obj_CarHUD.cs:35-38
        Assert.Contains("0 MPH", strings); // obj_CarHUD.cs:89
        Assert.Equal(2, strings.Count(s => s == "1")); // car # and gear, obj_CarHUD.cs:30, 54
        Assert.All(strings, s => Assert.All(s, ch => Assert.InRange(ch, ' ', '~')));

        // Screen-space offsets from (20, 20): car # (65, 17), rpm (23, 54), gear (92, 54), mph (132, 54).
        Assert.Equal(new System.Numerics.Vector2(85, 37), texts[0].Position);
        Assert.Equal(new System.Numerics.Vector2(43, 74), texts.Single(t => t.Text == "1000").Position);
        Assert.Equal(new System.Numerics.Vector2(112, 74), texts[2].Position);
        Assert.Equal(new System.Numerics.Vector2(152, 74), texts.Single(t => t.Text == "0 MPH").Position);

        var panel = Assert.Single(rec.Commands.OfType<TrianglesCommand>(), t => t.Texture?.Name == "CarPhysicsFarseer/HUD_flat");
        Assert.Equal(new System.Numerics.Vector2(20, 20), panel.Vertices[0].Position); // obj_CarHUD.cs:22

        // The HUD's untextured bars come after the panel: rpm, speed, steer, clutch, brake, throttle.
        var cmds = rec.Commands.ToList();
        int panelIndex = cmds.IndexOf(panel);
        var bars = cmds.Skip(panelIndex + 1).OfType<TrianglesCommand>().Where(t => t.Texture == null).ToList();
        Assert.Equal(6, bars.Count);
        // Rpm bar at 1000/19000: Rectangle(50, (int)(124 - 1.58), 20, (int)1.58 + 1) = (50, 122, 20, 2), yellow.
        Assert.Equal(new System.Numerics.Vector2(50, 122), bars[0].Vertices[0].Position);
        Assert.Equal(new System.Numerics.Vector2(70, 124), bars[0].Vertices[2].Position);
        Assert.Equal(CarHud.HudYellow, bars[0].Vertices[0].Colour);

        // After one step with no input the clutch is engaged (1, Game1.cs:462):
        // Rectangle(112, 194 - 30, 20, 30), orange. obj_CarHUD.cs:105
        rig.Steps(1);
        Assert.Equal(1f, rig.Demo.World!.Model.Clutch);
        cmds = rig.Draw().Commands.ToList();
        panelIndex = cmds.FindIndex(t => t is TrianglesCommand tc && tc.Texture?.Name == "CarPhysicsFarseer/HUD_flat");
        bars = cmds.Skip(panelIndex + 1).OfType<TrianglesCommand>().Where(t => t.Texture == null).ToList();
        Assert.Equal(6, bars.Count);
        Assert.Equal(new System.Numerics.Vector2(112, 164), bars[3].Vertices[0].Position);
        Assert.Equal(new System.Numerics.Vector2(132, 194), bars[3].Vertices[2].Position);
        Assert.Equal(CarHud.HudOrange, bars[3].Vertices[0].Colour);
    }
}
