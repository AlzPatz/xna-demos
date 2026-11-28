using System.Drawing;
using System.Numerics;
using System.Text.RegularExpressions;
using XnaDemos.Demos.PhonoJack;
using XnaDemos.Framework;

namespace XnaDemos.Tests.PhonoJack;

public class PhonoJackDemoTests
{
    private static readonly Size Virtual = new(1280, 720);
    private const float Dt = 1f / 60f;
    private const string Tiles = "PhonoJack/level/L1-BG1";
    private const string Sky = "PhonoJack/level/L1-BG2";
    private const string Blimp = "PhonoJack/level/Dstrip1";
    private const string Cursor = "PhonoJack/fx/target";
    private const string PlayerSprites = "PhonoJack/sprites/phonojack/";

    private sealed class Rig
    {
        public PhonoJackDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1280, 720, 1280, 720);

        public Rig(Random? random = null)
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), random ?? new Random(1), Virtual));
            // Leave the title: this step only switches screens (no level update, no Random call).
            Source.Keys.Add(Key.Enter);
            Steps(1);
            Source.Keys.Remove(Key.Enter);
            // Positions below are asserted in unswung screen space (the swing has its own tests).
            Demo.FinishSwing();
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

    /// <summary>Forces blimp spawns: Next(100) answers 1 on its first call (or on every call when <c>always</c>), 0 otherwise; fixed height and speed.</summary>
    private sealed class StubRandom : Random
    {
        private readonly bool _always;
        private int _rolls;
        public List<(int Min, int Max)> RangeCalls { get; } = new();
        public int HeightAnswer { get; init; } = 40;
        public int SpeedAnswer { get; init; } = 10;

        public StubRandom(bool always) { _always = always; }

        public override int Next(int maxValue)
        {
            _rolls++;
            return _always || _rolls == 1 ? 1 : 0;
        }

        public override int Next(int minValue, int maxValue)
        {
            RangeCalls.Add((minValue, maxValue));
            return minValue == 0 ? HeightAnswer : SpeedAnswer;
        }
    }

    private static TrianglesCommand[] Quads(DrawRecorder rec, string texture) =>
        rec.Commands.OfType<TrianglesCommand>().Where(c => c.Texture?.Name == texture).ToArray();

    [Fact]
    public void RegisteredWithTheLauncherDetails()
    {
        var demos = DemoRegistry.Discover(typeof(PhonoJackDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "phonojack");
        Assert.Equal(typeof(PhonoJackDemo), info.Type);
        Assert.Equal("PhonoJack", info.Attribute.Title);
        Assert.Equal(DemoSections.Demos, info.Attribute.Section);
        Assert.Equal(10, info.Attribute.Order); // first in Demos (operator, 2026-11-28)
        Assert.Equal(2010, info.Attribute.Year);
        Assert.Equal(1280, info.Attribute.Width);
        Assert.Equal(720, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.True(typeof(PhonoJackDemo).IsSealed && typeof(PhonoJackDemo).IsPublic);
    }

    [Fact]
    public void LoadsLevelAndMaskAndStartsTheCursorAtThePlayerStart()
    {
        var rig = new Rig();
        Assert.Equal(102, rig.Demo.Level.TileCount);
        Assert.Equal(MaskClass.OffGrid, rig.Demo.Mask.At(1000, 300));
        Assert.Equal(400f, rig.Demo.CursorX);
        Assert.Equal(400f, rig.Demo.CursorY);
        // Centre clamps to x >= 640; y 400 is inside [360, 1176].
        Assert.Equal(0, rig.Demo.CameraLeft);
        Assert.Equal(40, rig.Demo.CameraTop);
        Assert.False(rig.Demo.WantsExit);
    }

    [Theory]
    [InlineData(Key.Right, 5f, 0f)]
    [InlineData(Key.D, 5f, 0f)]
    [InlineData(Key.Left, -5f, 0f)]
    [InlineData(Key.A, -5f, 0f)]
    [InlineData(Key.Up, 0f, -5f)]
    [InlineData(Key.W, 0f, -5f)]
    [InlineData(Key.Down, 0f, 5f)]
    [InlineData(Key.S, 0f, 5f)]
    public void ArrowsAndWasdMoveTheCursor5PxPerStep(Key key, float dx, float dy)
    {
        var rig = new Rig();
        rig.Demo.DebugCursor = true;
        rig.Source.Keys.Add(key);
        rig.Steps(10);
        Assert.Equal(400f + 10 * dx, rig.Demo.CursorX);
        Assert.Equal(400f + 10 * dy, rig.Demo.CursorY);
    }

    [Fact]
    public void CameraFollowsTheCursorAndClampsHalfAScreenInsideTheWorld()
    {
        var rig = new Rig();
        rig.Demo.DebugCursor = true;
        rig.Source.Keys.Add(Key.Right);
        rig.Steps(200); // x 400 -> 1400
        Assert.Equal(1400f, rig.Demo.CursorX);
        Assert.Equal(1400 - 640, rig.Demo.CameraLeft);

        rig.Demo.SetCursor(2000, 800);
        Assert.Equal(2000 - 640, rig.Demo.CameraLeft);
        Assert.Equal(800 - 360, rig.Demo.CameraTop);
        Assert.Equal(800 + 360, rig.Demo.CameraBottom);

        rig.Demo.SetCursor(-50, -50);
        Assert.Equal(0f, rig.Demo.CursorX);
        Assert.Equal(0, rig.Demo.CameraLeft);
        Assert.Equal(0, rig.Demo.CameraTop);

        rig.Demo.SetCursor(99999, 99999);
        Assert.Equal(4351f, rig.Demo.CursorX);
        Assert.Equal(1535f, rig.Demo.CursorY);
        Assert.Equal(4352 - 1280, rig.Demo.CameraLeft);
        Assert.Equal(1536 - 720, rig.Demo.CameraTop);
    }

    [Fact]
    public void LevelIsDrawnOffsetByTheCamera()
    {
        var rig = new Rig();
        rig.Demo.SetCursor(99999, 99999); // camera (3072, 816)
        var quads = Quads(rig.Draw(), Tiles);
        // Cell (16,3), tile 1 unflipped, world (4096, 768) -> screen (1024, -48).
        var q = Assert.Single(quads, c => c.Vertices[0].Position == new Vector2(1024, -48));
        Assert.Equal(new Vector2(256f / 1024f, 0f), q.Vertices[0].Uv);
        // Every level quad overlaps the 1280x720 view.
        Assert.All(quads, c =>
        {
            Assert.True(c.Vertices[2].Position.X > 0 && c.Vertices[0].Position.X < 1280);
            Assert.True(c.Vertices[2].Position.Y > 0 && c.Vertices[0].Position.Y < 720);
        });
    }

    [Fact]
    public void FlippedTilesHaveMirroredUvs()
    {
        var rig = new Rig();
        rig.Demo.SetCursor(0, 0);
        Assert.Equal(0, rig.Demo.CameraLeft);
        Assert.Equal(0, rig.Demo.CameraTop);
        var quads = Quads(rig.Draw(), Tiles);

        // Cell (0,0): tile 3 = sheet (768,0), flip 1: u swapped, v not.
        var h = Assert.Single(quads, c => c.Vertices[0].Position == new Vector2(0, 0));
        Assert.Equal(new Vector2(1.0f, 0f), h.Vertices[0].Uv);    // TL
        Assert.Equal(new Vector2(0.75f, 0f), h.Vertices[1].Uv);   // TR
        Assert.Equal(new Vector2(0.75f, 0.25f), h.Vertices[2].Uv); // BR
        Assert.Equal(new Vector2(1.0f, 0.25f), h.Vertices[3].Uv);  // BL
        Assert.Equal(new Vector2(256, 0), h.Vertices[1].Position);

        // Cell (0,2): tile 2 = sheet (512,0), flip 3: u and v swapped.
        var both = Assert.Single(quads, c => c.Vertices[0].Position == new Vector2(0, 512));
        Assert.Equal(new Vector2(0.75f, 0.25f), both.Vertices[0].Uv);
        Assert.Equal(new Vector2(0.5f, 0.25f), both.Vertices[1].Uv);
        Assert.Equal(new Vector2(0.5f, 0f), both.Vertices[2].Uv);
        Assert.Equal(new Vector2(0.75f, 0f), both.Vertices[3].Uv);

        // Empty cells are not drawn: only columns 0-4 rows 0-2 are in view, and only column 0 has tiles.
        Assert.Equal(3, quads.Length);
    }

    [Theory]
    [InlineData(0, PhonoJackLevel.FlipNone, SpriteFlip.None)]
    [InlineData(1, PhonoJackLevel.FlipHorizontal, SpriteFlip.FlipHorizontally)]
    [InlineData(2, PhonoJackLevel.FlipVertical, SpriteFlip.FlipVertically)]
    [InlineData(3, PhonoJackLevel.FlipBoth, SpriteFlip.FlipHorizontally | SpriteFlip.FlipVertically)]
    public void FlipCodesMapToSpriteFlip(int code, int named, SpriteFlip expected)
    {
        Assert.Equal(code, named);
        Assert.Equal(expected, PhonoJackDemo.ToSpriteFlip(code));
    }

    [Fact]
    public void MovingTheCameraByDxMovesEachLayerByDxTimesItsFactor()
    {
        var rig = new Rig();
        rig.Demo.DebugCursor = true;
        rig.Demo.SetCursor(2000, 700);
        var x0 = rig.Demo.LayerOffsetX.ToArray();
        int left0 = rig.Demo.CameraLeft;

        rig.Source.Keys.Add(Key.Right);
        rig.Steps(27); // 135 px
        int dx = rig.Demo.CameraLeft - left0;
        Assert.Equal(135, dx);

        var factors = rig.Demo.Level.Layers.Select(l => l.HorizontalFactor).ToArray();
        Assert.Equal(new[] { 0.04f, 0.08f, 0.12f, 0.17f, 0.3f }, factors);
        for (int i = 0; i < factors.Length; i++)
        {
            int moved = rig.Demo.LayerOffsetX[i] - x0[i];
            // The original truncates each offset to int (ParralaxLayer.cs:266), so within 1 px.
            Assert.True(Math.Abs(moved - dx * factors[i]) <= 1f, $"layer {i}: moved {moved}, expected {dx * factors[i]}");
        }
    }

    [Fact]
    public void MovingTheCameraByDyMovesEachLayerBottomByMinusDyTimesItsFactor()
    {
        var rig = new Rig();
        rig.Demo.DebugCursor = true;
        rig.Demo.SetCursor(2000, 600);
        var b0 = rig.Demo.LayerBottomEdge.ToArray();
        int bottom0 = rig.Demo.CameraBottom;

        rig.Source.Keys.Add(Key.Down);
        rig.Steps(50); // 250 px
        int dy = rig.Demo.CameraBottom - bottom0;
        Assert.Equal(250, dy);

        var factors = rig.Demo.Level.Layers.Select(l => l.VerticalFactor).ToArray();
        Assert.Equal(new[] { 0.008f, 0.035f, 0.042f, 0.052f, 0.07f }, factors);
        for (int i = 0; i < factors.Length; i++)
        {
            // Camera lower = less world below the screen = layer bottom rises (ParralaxLayer.cs:219).
            int moved = rig.Demo.LayerBottomEdge[i] - b0[i];
            Assert.True(Math.Abs(moved + dy * factors[i]) <= 1f, $"layer {i}: moved {moved}, expected {-dy * factors[i]}");
        }
    }

    [Fact]
    public void ParallaxBottomEdgeAtTheWorldFloorIsTheConfigOffset()
    {
        var rig = new Rig();
        rig.Demo.SetCursor(0, 99999); // camera bottom = world bottom
        Assert.Equal(1536, rig.Demo.CameraBottom);
        Assert.Equal(new[] { 720 - 438, 720 - 435, 720 - 425, 720 - 415, 720 + 40 }, rig.Demo.LayerBottomEdge.ToArray());
    }

    [Fact]
    public void ParallaxTilesStartAtMinusTheInTileOffset()
    {
        var rig = new Rig();
        rig.Demo.SetCursor(3000, 1000);
        var layer = rig.Demo.Level.Layers[4];
        int offset = rig.Demo.LayerOffsetX[4];
        Assert.Equal((int)(rig.Demo.CameraLeft * 0.3f), offset);
        int inTile = PhonoJackParallax.InTileX(layer, offset);
        int bottomRowTop = PhonoJackParallax.RowTop(layer, rig.Demo.LayerBottomEdge[4], layer.TilesHigh - 1);
        Assert.Equal(rig.Demo.LayerBottomEdge[4] - 256, bottomRowTop);

        var sky = Quads(rig.Draw(), Sky);
        // Layer 4's bottom row uses grid tile 2 = sheet (512, 512).
        var row = sky.Where(c => c.Vertices[0].Position.Y == bottomRowTop && c.Vertices[0].Uv == new Vector2(0.5f, 0.5f))
            .Select(c => c.Vertices[0].Position.X).OrderBy(x => x).ToArray();
        Assert.Equal(-inTile, row[0]);
        Assert.Equal(Enumerable.Range(0, row.Length).Select(k => (float)(-inTile + 256 * k)).ToArray(), row);
        Assert.True(row[^1] < 1280 && row[^1] + 256 >= 1280);
    }

    [Fact]
    public void ABlimpSpawnsFromTheInjectedRandomAndDrifts()
    {
        var random = new StubRandom(always: false) { HeightAnswer = 40, SpeedAnswer = 10 };
        var rig = new Rig(random);
        rig.Steps(1);

        var b = Assert.Single(rig.Demo.Blimps);
        // Height from Next(0, (int)(0.065 * 1536)) = Next(0, 99), speed from Next(3, 20) (BaseBackgroundObject.cs:98-99).
        Assert.Equal(new[] { (0, 99), (3, 20) }, random.RangeCalls.ToArray());
        Assert.Equal(120, b.FrameWidth);
        Assert.Equal(60, b.FrameHeight);
        Assert.Equal(40f, b.WorldY);
        Assert.Equal(-0.01f * 10, b.XSpeed);

        // Spawned at worldW * 0.35 + frameW / 2 + 200, then one 16 ms update.
        float start = (4352 * 0.35f) + (120 / 2) + 200;
        Assert.Equal(start + b.XSpeed * 16, b.WorldX, 3);

        float x1 = b.WorldX;
        rig.Steps(1);
        Assert.Equal(x1 + b.XSpeed * 16, b.WorldX, 3);
        Assert.Single(rig.Demo.Blimps);
    }

    [Fact]
    public void BlimpAnimatesAt150MsPerFrame()
    {
        var rig = new Rig(new StubRandom(always: false));
        rig.Steps(9); // 144 ms
        Assert.Equal(0, rig.Demo.Blimps[0].Frame);
        rig.Steps(1); // 160 ms > 150
        Assert.Equal(1, rig.Demo.Blimps[0].Frame);
    }

    [Fact]
    public void NoMoreThan200Blimps()
    {
        var rig = new Rig(new StubRandom(always: true));
        rig.Steps(250);
        Assert.Equal(200, rig.Demo.Blimps.Count);
    }

    [Fact]
    public void NoBlimpUnlessTheRollIsOne()
    {
        // Next(100) answers 0 after its first call: one blimp from step 1, none after.
        var rig = new Rig(new StubRandom(always: false));
        rig.Steps(50);
        Assert.Single(rig.Demo.Blimps);
    }

    [Fact]
    public void BlimpScreenPositionScrollsAt035OfTheCamera()
    {
        var rig = new Rig(new StubRandom(always: false));
        rig.Demo.DebugCursor = true;
        rig.Demo.SetCursor(3640, 400); // camera left 3000
        Assert.Equal(3000, rig.Demo.CameraLeft);
        rig.Steps(1);
        var b = rig.Demo.Blimps[0];
        Assert.Equal(b.WorldX - 0.35f * rig.Demo.CameraLeft, b.ScreenX, 3);
        Assert.Equal(b.WorldY - 0.065f * rig.Demo.CameraTop, b.ScreenY, 3);
        Assert.True(b.Visible);

        var rec = rig.Draw();
        var q = Assert.Single(Quads(rec, Blimp));
        // Origin at the frame centre (60, 30).
        Assert.Equal(b.ScreenX - 60, q.Vertices[0].Position.X, 3);
        Assert.Equal(b.ScreenY - 30, q.Vertices[0].Position.Y, 3);
        Assert.Equal(120f / 1560f, q.Vertices[1].Uv.X, 5);

        // Draw order: parallax, blimps, level, player, cross-hair (screenPlatformer.cs:306, :318, :377; PhonoJack.xml:9).
        var names = rec.Commands.OfType<TrianglesCommand>().Select(c => c.Texture?.Name).ToList();
        int sky = names.IndexOf(Sky), blimp = names.IndexOf(Blimp), tiles = names.IndexOf(Tiles), cursor = names.IndexOf(Cursor);
        int player = names.FindIndex(n => n != null && n.StartsWith(PlayerSprites, StringComparison.Ordinal));
        Assert.True(sky >= 0 && sky < blimp && blimp < tiles && tiles < player && player < cursor, string.Join(",", names));
        Assert.Equal(names.Count - 1, cursor);
    }

    [Fact]
    public void BlimpOffScreenIsNotDrawn()
    {
        var rig = new Rig(new StubRandom(always: false));
        rig.Steps(1); // camera left 0: screen x ~1782, past 1280 + 120
        Assert.False(rig.Demo.Blimps[0].Visible);
        Assert.Empty(Quads(rig.Draw(), Blimp));
    }

    [Fact]
    public void CrossHairIsCentredOnTheCursor()
    {
        var rig = new Rig();
        rig.Demo.DebugCursor = true;
        rig.Demo.SetCursor(2000, 800); // camera (1360, 440): cursor on screen at (640, 360)
        var q = Assert.Single(Quads(rig.Draw(), Cursor));
        Assert.Equal(new Vector2(590, 310), q.Vertices[0].Position);
    }

    [Fact]
    public void PadBackExitsAndEscapeIsLeftToTheShell()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.Escape);
        rig.Steps(3);
        Assert.False(rig.Demo.WantsExit);
        rig.Source.PadButtons.Add(PadButton.Back);
        rig.Steps(1);
        Assert.True(rig.Demo.WantsExit);
    }

    [Fact]
    public void DemoSourceIsAsciiWithNoHostLibraryNames()
    {
        var dir = Path.Combine(HostBoundaryTests.RepoRoot(), "src", "XnaDemos", "Demos", "PhonoJack");
        var files = Directory.GetFiles(dir, "*.cs");
        Assert.Contains(files, f => f.EndsWith("PhonoJackDemo.cs", StringComparison.Ordinal));
        var qualified = new Regex(@"\b(Yak2D|MiniAudioEx)\.[A-Za-z]");
        foreach (var f in files)
        {
            var text = File.ReadAllText(f);
            Assert.All(text, c => Assert.True(c == '\n' || c == '\r' || (c >= ' ' && c <= '~'), $"{Path.GetFileName(f)}: char {(int)c}"));
            Assert.DoesNotMatch(qualified, text);
        }
    }
}
