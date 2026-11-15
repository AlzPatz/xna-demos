using System.Drawing;
using XnaDemos.Demos.BeatPlatformer;
using XnaDemos.Framework;

namespace XnaDemos.Tests.BeatPlatformer;

public class BeatPlatformerDemoTests
{
    private static readonly Size Virtual = new(1280, 720);
    private const float Dt = 1f / 60f;

    private sealed class Rig
    {
        public BeatPlatformerDemo Demo { get; } = new();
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
    }

    [Fact]
    public void RegisteredWithTheLauncherDetails()
    {
        var demos = DemoRegistry.Discover(typeof(BeatPlatformerDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "beat-platformer");
        Assert.Equal(typeof(BeatPlatformerDemo), info.Type);
        Assert.Equal(DemoSections.Demos, info.Attribute.Section);
        Assert.Equal(30, info.Attribute.Order);
        Assert.Equal(2010, info.Attribute.Year);
        Assert.Equal(1280, info.Attribute.Width);
        Assert.Equal(720, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
    }

    [Fact]
    public void LoadsTheRealLevelAndSpawnsAtTheOriginalPosition()
    {
        var rig = new Rig();
        Assert.Equal(5120, rig.Demo.Mask.Width);
        Assert.Equal(1440, rig.Demo.Mask.Height);
        Assert.Equal(150f, rig.Demo.Player.X);
        Assert.Equal(200f, rig.Demo.Player.Y);
        Assert.False(rig.Demo.Player.FacingLeft);
        Assert.False(rig.Demo.WantsExit);
    }

    [Fact]
    public void IdlePlayerLandsAndStandsStillOnSolidGround()
    {
        var rig = new Rig();
        rig.Steps(180);
        var p = rig.Demo.Player;
        float x = p.X, y = p.Y;
        rig.Steps(120);
        Assert.Equal(x, p.X);
        Assert.Equal(y, p.Y);
        Assert.True(rig.Demo.Mask.IsEmpty((int)p.X, (int)p.Y), $"standing pixel ({p.X},{p.Y}) should be empty");
        Assert.False(rig.Demo.Mask.IsEmpty((int)p.X, (int)p.Y + 1), $"pixel below ({p.X},{p.Y + 1}) should be solid");
    }

    [Theory]
    [InlineData(Key.D)]
    [InlineData(Key.Right)]
    public void HoldingRightOrDWalksRight(Key key)
    {
        var rig = new Rig();
        rig.Steps(180);
        float x0 = rig.Demo.Player.X;
        rig.Source.Keys.Add(key);
        rig.Steps(30);
        Assert.True(rig.Demo.Player.X > x0, $"X {rig.Demo.Player.X} should be past {x0}");
        Assert.False(rig.Demo.Player.FacingLeft);
    }

    [Theory]
    [InlineData(Key.A)]
    [InlineData(Key.Left)]
    public void LeftOrAFacesLeft(Key key)
    {
        var rig = new Rig();
        rig.Steps(180);
        rig.Source.Keys.Add(key);
        rig.Steps(1);
        Assert.True(rig.Demo.Player.FacingLeft);
    }

    [Theory]
    [InlineData(Key.Space)]
    [InlineData(Key.Up)]
    [InlineData(Key.W)]
    public void JumpKeysLiftTheGroundedPlayer(Key key)
    {
        var rig = new Rig();
        rig.Steps(180);
        float y0 = rig.Demo.Player.Y;
        rig.Source.Keys.Add(key);
        rig.Steps(1);
        Assert.True(rig.Demo.Player.Y < y0, $"Y {rig.Demo.Player.Y} should be above {y0}");
    }

    [Fact]
    public void PadAJumpsAndPadBackExits()
    {
        var rig = new Rig();
        rig.Steps(180);
        float y0 = rig.Demo.Player.Y;
        rig.Source.PadButtons.Add(PadButton.A);
        rig.Steps(1);
        Assert.True(rig.Demo.Player.Y < y0);
        Assert.False(rig.Demo.WantsExit);

        rig.Source.PadButtons.Add(PadButton.Back);
        rig.Steps(1);
        Assert.True(rig.Demo.WantsExit);
    }

    [Fact]
    public void EscapeIsLeftToTheShell()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.Escape);
        rig.Steps(5);
        Assert.False(rig.Demo.WantsExit);
    }

    [Fact]
    public void CameraClampsAtTheLevelStart()
    {
        // Spawn x=150 is under half a screen from the left edge (BEPE.cs:382-388).
        var rig = new Rig();
        rig.Steps(1);
        Assert.Equal(0, rig.Demo.ScreenTopLeftX);
        Assert.Equal(rig.Demo.Player.X, rig.Demo.PlayerScreenX);
        Assert.Equal((int)(-640f * 0.2f), rig.Demo.Sky1PositionLeftX);
        Assert.Equal(rig.Demo.Sky1PositionLeftX + 1280, rig.Demo.Sky2PositionLeftX);
        Assert.Equal((int)(-640f * 0.35f), rig.Demo.BackGround1PositionLeftX);
        Assert.False(rig.Demo.TwoBackGroundsNeeded);
    }

    [Fact]
    public void DrawsAllSixBeatPlatformerTextures()
    {
        var rig = new Rig();
        rig.Steps(10);
        var rec = new DrawRecorder();
        rig.Demo.Draw(rec);

        var names = rec.Commands.OfType<TrianglesCommand>()
            .Where(c => c.Texture != null)
            .Select(c => c.Texture!.Name)
            .ToHashSet();
        foreach (var n in new[] { "sky", "hills", "level", "charstrip", "distortionman", "scratch" })
            Assert.Contains("BeatPlatformer/" + n, names);
        Assert.All(names, n => Assert.StartsWith("BeatPlatformer/", n));

        // Black clear first, then the sky.
        var first = Assert.IsType<TrianglesCommand>(rec.Commands[0]);
        Assert.Null(first.Texture);
        Assert.Equal(Colour.Black, first.Vertices[0].Colour);
    }

    [Fact]
    public void CharacterUsesTheOriginalCellOriginAndScale()
    {
        var rig = new Rig();
        rig.Steps(1);
        var rec = new DrawRecorder();
        rig.Demo.Draw(rec);
        var c = rec.Commands.OfType<TrianglesCommand>().Single(t => t.Texture?.Name == "BeatPlatformer/charstrip");

        // Source 220 wide at scale 0.5 = 110 px; origin (110, 315) * 0.5 = (55, 157.5) left/up of the position.
        float px = (int)rig.Demo.PlayerScreenX, py = (int)rig.Demo.PlayerScreenY;
        Assert.Equal(px - 55f, c.Vertices[0].Position.X, 3);
        Assert.Equal(py - 157.5f, c.Vertices[0].Position.Y, 3);
        Assert.Equal(110f, c.Vertices[1].Position.X - c.Vertices[0].Position.X, 3);
        Assert.Equal(335f * 0.5f, c.Vertices[3].Position.Y - c.Vertices[0].Position.Y, 3);
    }
}
