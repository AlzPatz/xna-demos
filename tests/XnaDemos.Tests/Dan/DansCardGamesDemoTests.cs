using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.Dan.Cards;
using XnaDemos.Demos.Dan.DansCardGames;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Dan;

public class DansCardGamesDemoTests
{
    private const float Dt = 1f / 60f;
    private static readonly Size Virtual = new(800, 480);

    private static DansCardGamesDemo Loaded()
    {
        var demo = new DansCardGamesDemo();
        demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
            new FakeSound(), new Random(1), Virtual));
        return demo;
    }

    /// <summary>A loaded demo driven one fixed step at a time through the real InputTracker.</summary>
    private sealed class Driver
    {
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(800, 480, 800, 480);

        public DansCardGamesDemo Demo { get; } = Loaded();
        public FakeInputSource Src { get; } = new();

        public void Step() => Demo.Update(Dt, _tracker.Step(Src, _box, Virtual));

        public void MoveTo(float x, float y) => Src.MousePosition = new Vector2(x, y);

        public void Press()
        {
            Src.MouseButtons.Add(MouseButton.Left);
            Step();
        }

        public void Release()
        {
            Src.MouseButtons.Remove(MouseButton.Left);
            Step();
        }

        public List<TrianglesCommand> Drawn()
        {
            var rec = new DrawRecorder();
            Demo.Draw(rec);
            return rec.Commands.OfType<TrianglesCommand>().ToList();
        }
    }

    [Fact]
    public void RegistryFindsDansCardGamesInDansCorner()
    {
        var demos = DemoRegistry.Discover(typeof(DansCardGamesDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "dans-card-games");
        Assert.Equal(typeof(DansCardGamesDemo), info.Type);
        Assert.Equal(DemoSections.DansCorner, info.Attribute.Section);
        Assert.Equal("Dan's early member berries", info.Attribute.Section);
        Assert.Equal(10, info.Attribute.Order);
        Assert.Equal(2010, info.Attribute.Year);
        Assert.Equal(800, info.Attribute.Width);
        Assert.Equal(480, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.False(new DansCardGamesDemo().WantsExit);
    }

    [Fact]
    public void LoadStacksAll52AtOriginInDeckOrderOnCornflowerBlue()
    {
        var demo = Loaded();
        Assert.Equal(CardArt.AllInFileOrder(), demo.DrawOrder.ToArray());
        Assert.All(demo.DrawOrder, c => Assert.Equal(Vector2.Zero, demo.PositionOf(c)));
        Assert.Null(demo.Held);

        var rec = new DrawRecorder();
        demo.Draw(rec);
        var tris = rec.Commands.OfType<TrianglesCommand>().ToList();
        Assert.Equal(53, tris.Count);

        var bg = tris[0];
        Assert.Null(bg.Texture);
        Assert.All(bg.Vertices, v => Assert.Equal(Colour.CornflowerBlue, v.Colour));
        Assert.Equal(new Vector2(0, 0), bg.Vertices[0].Position);
        Assert.Equal(new Vector2(800, 480), bg.Vertices[2].Position);

        for (int i = 0; i < 52; i++)
        {
            var sprite = tris[i + 1];
            Assert.Equal(CardArt.TexturePath(demo.DrawOrder[i]), sprite.Texture!.Name);
            Assert.Equal(Vector2.Zero, sprite.Vertices[0].Position);
            Assert.Equal(new Vector2(72, 96), sprite.Vertices[2].Position);
            Assert.All(sprite.Vertices, v => Assert.Equal(Colour.White, v.Colour));
        }
        // File 52 (Two of Diamonds) is on top, as in the original.
        Assert.Equal(new Card(CardSuit.Diamonds, CardValue.Two), demo.DrawOrder[^1]);
    }

    [Fact]
    public void DragPicksTopmostOfTwoOverlappingAndMovesItExactly()
    {
        var d = new Driver();
        var a = d.Demo.DrawOrder[^2];
        var b = d.Demo.DrawOrder[5];
        d.Demo.SetPosition(a, new Vector2(100, 100));
        d.Demo.SetPosition(b, new Vector2(120, 110));

        // (130,130) is inside both; A is later in the draw order, so it is on top.
        d.MoveTo(130, 130);
        d.Press();
        Assert.Equal(a, d.Demo.Held);
        Assert.Equal(new Vector2(100, 100), d.Demo.PositionOf(a));

        // Drag by (40,25).
        d.MoveTo(170, 155);
        d.Step();
        Assert.Equal(new Vector2(140, 125), d.Demo.PositionOf(a));
        Assert.Equal(new Vector2(120, 110), d.Demo.PositionOf(b));

        d.Release();
        Assert.Null(d.Demo.Held);
        d.MoveTo(300, 300);
        d.Step();
        Assert.Equal(new Vector2(140, 125), d.Demo.PositionOf(a));

        Assert.Equal(a, d.Demo.DrawOrder[^1]);
        Assert.Equal(52, d.Demo.DrawOrder.Count);
        var last = d.Drawn()[^1];
        Assert.Equal(CardArt.TexturePath(a), last.Texture!.Name);
        Assert.Equal(new Vector2(140, 125), last.Vertices[0].Position);
    }

    [Fact]
    public void PressWhereOnlyTheLowerCardIsPicksItAndBringsItToTop()
    {
        var d = new Driver();
        var a = d.Demo.DrawOrder[^2];
        var b = d.Demo.DrawOrder[5];
        d.Demo.SetPosition(a, new Vector2(100, 100));
        d.Demo.SetPosition(b, new Vector2(120, 110));

        // A covers x 100..172, y 100..196; B covers x 120..192, y 110..206. (180,200) is in B only.
        d.MoveTo(180, 200);
        d.Press();
        Assert.Equal(b, d.Demo.Held);
        Assert.Equal(b, d.Demo.DrawOrder[^1]);
        Assert.Equal(52, d.Demo.DrawOrder.Count);
        Assert.Equal(52, d.Demo.DrawOrder.Distinct().Count());

        d.MoveTo(170, 190);
        d.Step();
        Assert.Equal(new Vector2(110, 100), d.Demo.PositionOf(b));
        d.Release();
        Assert.Equal(CardArt.TexturePath(b), d.Drawn()[^1].Texture!.Name);
    }

    [Fact]
    public void PressOnEmptyTablePicksNothingAndEdgesAreStrict()
    {
        var d = new Driver();
        d.MoveTo(400, 300);
        d.Press();
        Assert.Null(d.Demo.Held);
        d.Release();

        // On the stack's right edge x = 72: strict inequality, so no card (legacy Game1.cs:112).
        d.MoveTo(72, 50);
        d.Press();
        Assert.Null(d.Demo.Held);
        d.Release();
    }

    [Fact]
    public void DragIsClampedInsideTheScreen()
    {
        var d = new Driver();
        var top = d.Demo.DrawOrder[^1];
        d.MoveTo(10, 10);
        d.Press();
        Assert.Equal(top, d.Demo.Held);

        d.MoveTo(5000, 5000);
        d.Step();
        Assert.Equal(new Vector2(800 - 72, 480 - 96), d.Demo.PositionOf(top));

        d.MoveTo(-5000, -5000);
        d.Step();
        Assert.Equal(Vector2.Zero, d.Demo.PositionOf(top));
        d.Release();
    }
}
