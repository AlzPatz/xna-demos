using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.Shmup;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Shmup;

public class ShmupDemoTests
{
    private static readonly Size Virtual = new(1280, 720);
    private const float Dt = 1f / 60f;
    private const float Ms = Dt * 1000f;

    /// <summary>Next(min, max) always gives max - 1; NextDouble always gives 0.5.</summary>
    private sealed class MaxRandom : Random
    {
        public override int Next(int minValue, int maxValue) => maxValue - 1;
        public override double NextDouble() => 0.5;
    }

    private sealed class Rig
    {
        public ShmupDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1280, 720, 1280, 720);

        public Rig(Random? random = null)
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), random ?? new Random(1), Virtual));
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

    private static Matrix3x2 Composed(float rotation) =>
        Matrix3x2.CreateTranslation(-640, -360) * Matrix3x2.CreateRotation(rotation) *
        Matrix3x2.CreateScale(0.75f) * Matrix3x2.CreateTranslation(640, 360);

    private static void AssertMatrix(Matrix3x2 expected, Matrix3x2 actual, float tol = 1e-4f)
    {
        Assert.Equal(expected.M11, actual.M11, tol);
        Assert.Equal(expected.M12, actual.M12, tol);
        Assert.Equal(expected.M21, actual.M21, tol);
        Assert.Equal(expected.M22, actual.M22, tol);
        Assert.Equal(expected.M31, actual.M31, tol);
        Assert.Equal(expected.M32, actual.M32, tol);
    }

    // ---- Registry and sources ----

    [Fact]
    public void ShmupIsListedUnderToysWithItsDetails()
    {
        var demos = DemoRegistry.Discover(typeof(ShmupDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "shmup");
        Assert.Equal(typeof(ShmupDemo), info.Type);
        Assert.Equal(DemoSections.Toys, info.Attribute.Section);
        Assert.Equal(40, info.Attribute.Order);
        Assert.Equal(2010, info.Attribute.Year);
        Assert.Equal(1280, info.Attribute.Width);
        Assert.Equal(720, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.False(info.Attribute.PointSampling);
        Assert.Equal("PhonoShmup prototype, with MistaMerlin", info.Attribute.Blurb);
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));

        var toys = demos.Where(d => d.Attribute.Section == DemoSections.Toys).Select(d => d.Id).ToList();
        Assert.True(toys.IndexOf("ripple") >= 0 && toys.IndexOf("shmup") > toys.IndexOf("ripple"),
            "shmup is listed after ripple: " + string.Join(", ", toys));
    }

    [Fact]
    public void ShmupSourcesStayOffTheHostLibraryAndAreAscii()
    {
        var dir = Path.Combine(HostBoundaryTests.RepoRoot(), "src", "XnaDemos", "Demos", "Shmup");
        var files = Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories).ToList();
        Assert.True(files.Count >= 4, $"Expected the Shmup sources under {dir}, found {files.Count}");
        // The library name is split so this file does not itself contain the patterns it bans.
        const string lib = "Yak" + "2D";
        foreach (var f in files)
        {
            var text = File.ReadAllText(f);
            Assert.DoesNotMatch(@"\busing\s+" + lib + @"\b", text);
            Assert.DoesNotMatch(@"\b" + lib + @"\.[A-Za-z]", text);
            Assert.All(text, c => Assert.True(c == '\n' || c == '\r' || (c >= ' ' && c <= '~'), $"{f}: non-ASCII char {(int)c}"));
        }
    }

    [Fact]
    public void PortedConstantsMatchTheOriginal()
    {
        Assert.Equal(0.0025f, ShmupDemo.RotationFactor);          // LevelDirector.cs:41
        Assert.Equal(60, ShmupDemo.BorderTop);                    // LevelDirector.cs:37
        Assert.Equal(660, ShmupDemo.BorderBottom);                // LevelDirector.cs:38
        Assert.Equal(0.75f, ShmupCamera.Zoom);                    // LevelDirector.cs:199
        Assert.Equal(3.5f, ShmupPhono.SpeedPx);                   // PhonoJack.cs:21
        Assert.Equal(140, ShmupPhono.FrameWidthPx);               // PhonoJack.cs:19
        Assert.Equal(120, ShmupPhono.FrameDurationMs);            // PhonoJack.cs:20
        Assert.Equal(50, ShmupButton.FrameWidthPx);               // Button.cs:27
        Assert.Equal(150, ShmupButton.FrameDurationMs);           // Button.cs:30
        Assert.Equal(0.75f, ShmupButtonManager.Speed);            // ButtonManager.cs:16
        Assert.Equal(100f, ShmupButtonManager.FirstSpawnTimeMs);  // ButtonManager.cs:17
        Assert.Equal(200, ShmupButtonManager.SpawnFactor);        // ButtonManager.cs:23
        Assert.Equal(new Vector2(-0.4f, 0), ShmupBackLayer.Trajectory); // BackLayer.cs:14
        Assert.Equal(128, ShmupBackLayer.TileSize);
        Assert.Equal(20, ShmupBackLayer.TileCount);
        Assert.Equal(new Vector2(-0.3f, 0), ShmupForeLayer.Trajectory); // ForeLayer.cs:14
        Assert.Equal(256, ShmupForeLayer.TileSize);
        Assert.Equal(8, ShmupForeLayer.TileCount);
        Assert.Equal(-580, ShmupForeLayer.CanvasStart);
        Assert.Equal(600, ShmupForeLayer.CanvasPlaying);
        // Button.cs:11-17
        Assert.Equal(new[] { "Blue", "Red", "Green", "Yellow" }, Enum.GetNames<ShmupColour>());
    }

    // ---- Acceptance 1: camera ----

    [Fact]
    public void A1_CameraAtStartIsZoomAboutTheScreenCentre()
    {
        var rig = new Rig();
        var m = rig.Demo.CameraTransform;
        Assert.Equal(0f, rig.Demo.Rotation);
        Assert.Equal(0.75f, m.M11, 1e-6f);
        Assert.Equal(0.75f, m.M22, 1e-6f);
        Assert.Equal(0f, m.M12, 1e-6f);
        Assert.Equal(0f, m.M21, 1e-6f);
        Assert.Equal(160f, m.M31, 1e-4f);
        Assert.Equal(90f, m.M32, 1e-4f);

        // Phono at (200, 360) lands at 0.75 * (200, 360) + (160, 90).
        var rec = rig.Draw();
        var phono = rec.Commands.OfType<TrianglesCommand>().Single(c => c.Texture?.Name == "Shmup/PhonoFlyMid_140x80");
        Assert.Equal(310f, phono.Vertices[0].Position.X, 1e-3f);
        Assert.Equal(360f, phono.Vertices[0].Position.Y, 1e-3f);
    }

    [Fact]
    public void A1_CameraAfterTenSecondsFollowsTheRotationRate()
    {
        var rig = new Rig(new Random(7));
        float prev = rig.Demo.Rotation;
        for (int i = 0; i < 600; i++)
        {
            rig.Steps(1);
            float step = rig.Demo.Rotation - prev;
            Assert.True(MathF.Abs(step) <= ShmupDemo.RotationFactor, $"step {i}: rotation changed by {step}");
            prev = rig.Demo.Rotation;
        }
        Assert.True(MathF.Abs(rig.Demo.Rotation) <= 600 * 0.0025f);
        AssertMatrix(Composed(rig.Demo.Rotation), rig.Demo.CameraTransform);
    }

    [Fact]
    public void A1_CameraAtTenSecondsMatchesTheOriginalConstantsExactly()
    {
        // Scripted draws: target = Next(-45, 45) = 44 degrees, span = 0.0025 * 0.5 rad per update.
        // Update 1 picks the direction (no turn); updates 2..600 each add the span
        // (LevelDirector.cs:120-142). 44 degrees = 0.768 rad is not reached until update ~615.
        var rig = new Rig(new MaxRandom());
        rig.Steps(600);

        float span = (float)(0.0025f * 0.5);
        float expected = 0f;
        for (int k = 2; k <= 600; k++) expected += span;

        Assert.Equal(span, rig.Demo.RotationSpan);
        Assert.Equal((float)(Math.PI * 44 / 180.0), rig.Demo.TargetRotation, 1e-6f);
        Assert.Equal(expected, rig.Demo.Rotation, 1e-6f);
        Assert.Equal(599 * 0.00125f, rig.Demo.Rotation, 1e-4f);
        AssertMatrix(Composed(expected), rig.Demo.CameraTransform);

        // The world point at the camera centre stays put; a point 100 px right of it turns by the rotation.
        var p = Vector2.Transform(new Vector2(740, 360), rig.Demo.CameraTransform);
        Assert.Equal(640 + 75 * MathF.Cos(expected), p.X, 1e-3f);
        Assert.Equal(360 + 75 * MathF.Sin(expected), p.Y, 1e-3f);
    }

    // ---- Acceptance 2: Phono ----

    [Fact]
    public void A2_HoldingUpForOneSecondMovesPhonoAtTheOriginalSpeed()
    {
        var rig = new Rig();
        Assert.Equal(new Vector2(200, 360), rig.Demo.PhonoPosition); // LevelDirector.cs:50
        rig.Source.Keys.Add(Key.Up);
        for (int i = 1; i <= 60; i++)
        {
            rig.Steps(1);
            Assert.Equal(360f - 3.5f * i, rig.Demo.PhonoPosition.Y);
        }
        Assert.Equal(150f, rig.Demo.PhonoPosition.Y);
        Assert.Equal(200f, rig.Demo.PhonoPosition.X);
    }

    [Fact]
    public void A2_PhonoClampsAtTheTopBorder()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.Up);
        rig.Steps(180);
        rig.Source.Keys.Remove(Key.Up);
        rig.Steps(1);
        Assert.Equal(60f, rig.Demo.PhonoPosition.Y); // LevelDirector.cs:155-157
    }

    [Fact]
    public void A2_PhonoClampsAtTheBottomBorder()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.S);
        rig.Steps(300);
        rig.Source.Keys.Remove(Key.S);
        rig.Steps(1);
        Assert.Equal(580f, rig.Demo.PhonoPosition.Y); // 660 - 80, LevelDirector.cs:158-160

        var rig2 = new Rig();
        rig2.Source.Keys.Add(Key.Down);
        rig2.Steps(300);
        rig2.Source.Keys.Clear();
        rig2.Steps(1);
        Assert.Equal(580f, rig2.Demo.PhonoPosition.Y);
    }

    [Fact]
    public void A2_WAndDPadUpMoveLikeUpAndDownWins()
    {
        var w = new Rig();
        w.Source.Keys.Add(Key.W);
        w.Steps(10);
        Assert.Equal(325f, w.Demo.PhonoPosition.Y);

        var pad = new Rig();
        pad.Source.PadButtons.Add(PadButton.DPadUp);
        pad.Steps(10);
        Assert.Equal(325f, pad.Demo.PhonoPosition.Y);

        var stick = new Rig();
        stick.Source.LeftStick = new Vector2(0, 0.9f);
        stick.Steps(10);
        Assert.Equal(395f, stick.Demo.PhonoPosition.Y);

        // Down wins over Up, LevelDirector.cs:103-110.
        var both = new Rig();
        both.Source.Keys.Add(Key.Up);
        both.Source.Keys.Add(Key.Down);
        both.Steps(10);
        Assert.Equal(395f, both.Demo.PhonoPosition.Y);
    }

    [Fact]
    public void PadBackAsksToExit()
    {
        var rig = new Rig();
        Assert.False(rig.Demo.WantsExit);
        rig.Source.PadButtons.Add(PadButton.Back);
        rig.Steps(1);
        Assert.True(rig.Demo.WantsExit);
    }

    // ---- Acceptance 3: buttons ----

    [Fact]
    public void A3_TopColourDrawIsYellowNow()
    {
        // With Next(min, max) = max - 1 the colour draw is 3 = Yellow. The original Next(0, 3) would
        // have given 2 = Green, so yellow could never appear.
        int originalPick = new MaxRandom().Next(0, 3);
        Assert.Equal(ShmupColour.Green, (ShmupColour)originalPick);

        // First spawn once the summed frame time passes 100 ms (ButtonManager.cs:17,56). Six float
        // steps of 16.666668 ms sum to just over 100, so count the steps with the same float sum.
        int spawnStep = 0;
        float sum = 0f;
        while (!(ShmupButtonManager.FirstSpawnTimeMs < sum)) { sum += Ms; spawnStep++; }
        Assert.InRange(spawnStep, 6, 7);

        var rig = new Rig(new MaxRandom());
        rig.Steps(spawnStep - 1);
        Assert.Empty(rig.Demo.ButtonManager.Buttons);
        rig.Steps(1);
        var button = Assert.Single(rig.Demo.ButtonManager.Buttons);
        Assert.Equal(ShmupColour.Yellow, button.ButtonColour);
        Assert.Equal(1, rig.Demo.ButtonManager.SpawnCounts[(int)ShmupColour.Yellow]);

        // Spawned at 1280 + 300 + 50 (ButtonManager.cs:90), y = Next(60, 610) - rotation = 609 - 0.
        // It already moved once this update: -5 * 0.75 then -5 again (Button.cs:62, Entity.cs:72).
        Assert.Equal(1630f - 8.75f, button.Position.X, 1e-3f);
        Assert.Equal(609f - rig.Demo.Rotation, button.Position.Y, 1e-3f);
        for (int i = 0; i < 20; i++)
        {
            float x = button.Position.X;
            rig.Steps(1);
            Assert.Equal(x - 8.75f, button.Position.X, 1e-3f);
        }
    }

    [Fact]
    public void A3_SixtySecondsSpawnsEveryColourIncludingYellow()
    {
        // The worker could not run code to pick one seed, so look for a seed that shows all four.
        int found = -1;
        int yellowSeeds = 0;
        for (int seed = 0; seed < 100; seed++)
        {
            var rig = new Rig(new Random(seed));
            rig.Steps(60 * 60);
            var counts = rig.Demo.ButtonManager.SpawnCounts;
            if (counts[(int)ShmupColour.Yellow] > 0) yellowSeeds++;
            if (counts.All(c => c > 0))
            {
                found = seed;
                break;
            }
        }
        Assert.True(found >= 0, "no seed in 0..99 spawned all four colours in 60 s");
        Assert.True(yellowSeeds > 0);
    }

    [Fact]
    public void ButtonsLeaveOnceFullyOffScreen()
    {
        var rig = new Rig(new MaxRandom());
        rig.Steps(7);
        var button = Assert.Single(rig.Demo.ButtonManager.Buttons);
        // From 1621.25 at -8.75 per update it passes x < -50 after 191 more updates.
        rig.Steps(200);
        Assert.DoesNotContain(button, rig.Demo.ButtonManager.Buttons);
    }

    // ---- Acceptance 4: layers ----

    [Fact]
    public void A4_BackLayerScrollsAtPointFourPixelsPerMs()
    {
        var rig = new Rig();
        var back = rig.Demo.BackLayer;
        var before = back.Rows.Select(r => r.Select(t => t.Position).ToArray()).ToArray();
        var firstTile = back.Rows[0][0];
        Assert.Equal(new Vector2(0, -384), firstTile.Position); // BackLayer.cs:24-38
        rig.Steps(1);
        for (int r = 0; r < before.Length; r++)
        {
            Assert.Equal(20, back.Rows[r].Count);
            for (int i = 0; i < before[r].Length; i++)
            {
                Assert.Equal(before[r][i].X + -0.4f * Ms, back.Rows[r][i].Position.X, 1e-3f);
                Assert.Equal(before[r][i].Y, back.Rows[r][i].Position.Y);
            }
        }
        rig.Steps(59);
        Assert.Equal(-400f, firstTile.Position.X, 0.1f);
    }

    [Fact]
    public void A4_ForeLayerScrollsAtPointThreePixelsPerMs()
    {
        var rig = new Rig();
        var fore = rig.Demo.ForeLayer;
        var strips = fore.Strips;
        var tiles = strips.Select(s => s.ToArray()).ToArray();
        var before = tiles.Select(s => s.Select(t => t.Position).ToArray()).ToArray();
        Assert.Equal(-512f, fore.UpperWall[0].Position.X); // ForeLayer.cs:42
        var lastColumn = fore.UpperWall[7];
        Assert.Equal(1280f, lastColumn.Position.X);

        rig.Steps(1);
        // Column 0 started at exactly -512, so it passed -(2 * 256) and wrapped on update 1 (ForeLayer.cs:129).
        var after = fore.Strips;
        for (int s = 0; s < tiles.Length; s++)
        {
            Assert.Equal(8, after[s].Count);
            Assert.DoesNotContain(tiles[s][0], after[s]);
            for (int i = 1; i < 8; i++)
            {
                Assert.Same(tiles[s][i], after[s][i - 1]);
                Assert.Equal(before[s][i].X + -0.3f * Ms, tiles[s][i].Position.X, 1e-3f);
                Assert.Equal(before[s][i].Y, tiles[s][i].Position.Y);
            }
            // The new column sits one tile right of the last.
            Assert.Equal(after[s][6].Position.X + 256f, after[s][7].Position.X, 1e-3f);
        }

        rig.Steps(59);
        Assert.Equal(1280f - 300f, lastColumn.Position.X, 0.1f);
    }

    [Fact]
    public void A4_LayersMoveByTheirOwnFactorWhileTheCameraTurns()
    {
        var rig = new Rig(new MaxRandom());
        var backTile = rig.Demo.BackLayer.Rows[3][5];
        var foreTile = rig.Demo.ForeLayer.LowerBorder[4];
        float back0 = backTile.Position.X, fore0 = foreTile.Position.X;
        rig.Steps(30);
        Assert.NotEqual(0f, rig.Demo.Rotation);
        float backMoved = backTile.Position.X - back0;
        float foreMoved = foreTile.Position.X - fore0;
        Assert.Equal(-0.4f * 500f, backMoved, 0.1f);
        Assert.Equal(-0.3f * 500f, foreMoved, 0.1f);
        Assert.Equal(0.4f / 0.3f, backMoved / foreMoved, 1e-3f);
    }

    // ---- Drawing ----

    [Fact]
    public void DrawsBackgroundThenWorldThroughTheCameraWithNoText()
    {
        var rig = new Rig(new MaxRandom());
        rig.Steps(30);
        var rec = rig.Draw();
        Assert.Empty(rec.Commands.OfType<TextCommand>());

        var bg = Assert.IsType<TrianglesCommand>(rec.Commands[0]);
        Assert.Null(bg.Texture);
        Assert.Equal(Colour.CornflowerBlue, bg.Vertices[0].Colour);
        Assert.Equal(Vector2.Zero, bg.Vertices[0].Position);
        Assert.Equal(new Vector2(1280, 720), bg.Vertices[2].Position);

        var tris = rec.Commands.OfType<TrianglesCommand>().Skip(1).ToList();
        Assert.All(tris, c => Assert.StartsWith("Shmup/", c.Texture!.Name));
        Assert.Equal(400, tris.Count(c => c.Texture!.Name == "Shmup/ShmupBG_128x128"));
        Assert.Equal(64, tris.Count(c => c.Texture!.Name == "Shmup/ShmupFG-MG_256x256"));
        Assert.Equal("Shmup/ShmupBG_128x128", tris[0].Texture!.Name);
        Assert.Equal("Shmup/PhonoFlyMid_140x80", tris[^1].Texture!.Name);
        Assert.Equal("Shmup/ButtonYellow_50x50", tris[^2].Texture!.Name);

        // Phono's quad is its world rectangle through the camera.
        var m = rig.Demo.CameraTransform;
        var p = rig.Demo.PhonoPosition;
        var expected = Vector2.Transform(p, m);
        Assert.Equal(expected.X, tris[^1].Vertices[0].Position.X, 1e-3f);
        Assert.Equal(expected.Y, tris[^1].Vertices[0].Position.Y, 1e-3f);
        var expectedBr = Vector2.Transform(p + new Vector2(140, 80), m);
        Assert.Equal(expectedBr.X, tris[^1].Vertices[2].Position.X, 1e-3f);
        Assert.Equal(expectedBr.Y, tris[^1].Vertices[2].Position.Y, 1e-3f);
    }
}
