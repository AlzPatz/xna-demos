using System.Drawing;
using System.Text.RegularExpressions;
using XnaDemos.Demos.Dan.Snake;
using XnaDemos.Framework;
using Heading = XnaDemos.Demos.Dan.Snake.SnakeDemo.Heading;

namespace XnaDemos.Tests.Dan.Snake;

public class SnakeDemoTests
{
    private const float Dt = 1f / 60f;
    private static readonly Size Virtual = new(600, 600);

    private static readonly string[] TextureNames =
    {
        "Dan/Snake/snakeHead", "Dan/Snake/snakeMiddlePart1", "Dan/Snake/snakeMiddlePart2",
        "Dan/Snake/snakeLeft", "Dan/Snake/snakeRight", "Dan/Snake/snakeTail", "Dan/Snake/apple",
    };

    private static SnakeDemo Loaded()
    {
        var demo = new SnakeDemo();
        demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
            new FakeSound(), new Random(1), Virtual));
        return demo;
    }

    /// <summary>A loaded demo driven one fixed step at a time through the real InputTracker.</summary>
    private sealed class Driver
    {
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(600, 600, 600, 600);

        public SnakeDemo Demo { get; } = Loaded();
        public FakeInputSource Src { get; } = new();

        public void Step() => Demo.Update(Dt, _tracker.Step(Src, _box, Virtual));

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Step();
        }

        /// <summary>Holds the key for one step (a press), then releases it for one step.</summary>
        public void Tap(Key key)
        {
            Src.Keys.Add(key);
            Step();
            Src.Keys.Remove(key);
        }
    }

    private static List<DrawCommand> Drawn(SnakeDemo demo)
    {
        var rec = new DrawRecorder();
        demo.Draw(rec);
        return rec.Commands.ToList();
    }

    private static List<string> Texts(SnakeDemo demo) =>
        Drawn(demo).OfType<TextCommand>().Select(t => t.Text).ToList();

    private static readonly (int X, int Y)[] Straight = { (5, 5), (4, 5), (3, 5) };

    [Fact]
    public void RegistryFindsSnakeInDansCorner()
    {
        var demos = DemoRegistry.Discover(typeof(SnakeDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "snake");
        Assert.Equal(typeof(SnakeDemo), info.Type);
        Assert.Equal(DemoSections.DansCorner, info.Attribute.Section);
        Assert.Equal(30, info.Attribute.Order);
        Assert.Equal(2009, info.Attribute.Year);
        Assert.Equal(600, info.Attribute.Width);
        Assert.Equal(600, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.False(new SnakeDemo().WantsExit);

        foreach (var name in TextureNames)
            Assert.True(File.Exists(AssetTextures.PathFor(AppContext.BaseDirectory, name)), name);
    }

    [Fact]
    public void LoadStartsAtTheOriginalLengthHeadingRightWithBodyToTheLeft()
    {
        var demo = Loaded();
        Assert.Equal(4, demo.Length);
        Assert.Equal(Heading.Right, demo.CurrentHeading);
        Assert.Equal(0, demo.Score);
        Assert.False(demo.IsGameOver);

        var head = demo.Cells[0];
        Assert.InRange(head.X, 1, 18);
        Assert.InRange(head.Y, 1, 18);
        for (int i = 0; i < demo.Length; i++)
            Assert.Equal(((head.X - i + 20) % 20, head.Y), demo.Cells[i]);

        Assert.NotNull(demo.Apple);
        Assert.DoesNotContain(demo.Apple!.Value, demo.Cells);
    }

    [Fact]
    public void OneStepMovesTheHeadOneCellInItsHeading()
    {
        var demo = Loaded();
        demo.SetState(Straight, Heading.Right);
        demo.StepOnce();
        Assert.Equal((6, 5), demo.Cells[0]);
        Assert.Equal((5, 5), demo.Cells[1]);
        Assert.Equal(Heading.Right, demo.CurrentHeading);
    }

    [Theory]
    [InlineData(Key.A)]
    [InlineData(Key.Left)]
    public void LeftTurnFromHeadingRightGivesUp(Key key)
    {
        // The original's 'a' from heading right gives up (legacy Form1.cs:403-437), y grows downwards.
        var d = new Driver();
        d.Demo.SetState(Straight, Heading.Right);
        d.Tap(key);
        d.Demo.StepOnce();
        Assert.Equal(Heading.Up, d.Demo.CurrentHeading);
        Assert.Equal((5, 4), d.Demo.Cells[0]);
    }

    [Theory]
    [InlineData(Key.D)]
    [InlineData(Key.Right)]
    public void RightTurnFromHeadingRightGivesDown(Key key)
    {
        var d = new Driver();
        d.Demo.SetState(Straight, Heading.Right);
        d.Tap(key);
        d.Demo.StepOnce();
        Assert.Equal(Heading.Down, d.Demo.CurrentHeading);
        Assert.Equal((5, 6), d.Demo.Cells[0]);
    }

    [Fact]
    public void LeavingTheRightEdgeWrapsToXZero()
    {
        var demo = Loaded();
        demo.SetState(new[] { (19, 7), (18, 7), (17, 7) }, Heading.Right);
        demo.StepOnce();
        Assert.Equal((0, 7), demo.Cells[0]);
        Assert.False(demo.IsGameOver);
    }

    [Fact]
    public void EatingGrowsScoresAndRespawnsTheAppleOnAFreeCell()
    {
        var demo = Loaded();
        demo.SetState(Straight, Heading.Right);
        demo.SetApple((6, 5));
        demo.StepOnce();

        Assert.Equal(4, demo.Length);
        Assert.Equal(1, demo.Score);
        Assert.Equal(new[] { (6, 5), (5, 5), (4, 5), (3, 5) }, demo.Cells.ToArray());
        Assert.NotNull(demo.Apple);
        var apple = demo.Apple!.Value;
        Assert.InRange(apple.X, 0, 19);
        Assert.InRange(apple.Y, 0, 19);
        Assert.DoesNotContain(apple, demo.Cells);
    }

    [Fact]
    public void AppleSpawnIsDeterministicForTheSameSeed()
    {
        var a = Loaded();
        var b = Loaded();
        Assert.Equal(a.Cells.ToArray(), b.Cells.ToArray());
        Assert.Equal(a.Apple, b.Apple);
    }

    [Fact]
    public void RunningIntoYourselfIsGameOverAndEnterRestarts()
    {
        var d = new Driver();
        // Eat once (score 1), then the next step right runs into the body at (6,5).
        d.Demo.SetState(new[] { (4, 5), (4, 6), (5, 6), (6, 6), (6, 5), (7, 5), (8, 5) }, Heading.Right);
        d.Demo.SetApple((5, 5));
        d.Demo.StepOnce();
        Assert.Equal(1, d.Demo.Score);
        Assert.False(d.Demo.IsGameOver);

        d.Demo.StepOnce();
        Assert.True(d.Demo.IsGameOver);

        var frozen = d.Demo.Cells.ToArray();
        d.Steps(48);
        d.Tap(Key.D);
        d.Steps(48);
        Assert.Equal(frozen, d.Demo.Cells.ToArray());
        Assert.True(d.Demo.IsGameOver);

        var texts = Texts(d.Demo);
        Assert.Contains("Enter to play again", texts);
        Assert.Contains("Game over - score 1", texts);
        Assert.Contains("Score: 1", texts);

        d.Tap(Key.Enter);
        Assert.False(d.Demo.IsGameOver);
        Assert.Equal(4, d.Demo.Length);
        Assert.Equal(0, d.Demo.Score);
        Assert.Equal(Heading.Right, d.Demo.CurrentHeading);
        Assert.DoesNotContain("Enter to play again", Texts(d.Demo));
    }

    [Fact]
    public void EnteringTheCellTheTailLeavesIsNotACrash()
    {
        var demo = Loaded();
        // A 2x2 loop: the head moves into the cell the tail is leaving.
        demo.SetState(new[] { (5, 5), (5, 6), (6, 6), (6, 5) }, Heading.Right);
        demo.SetApple((0, 0));
        demo.StepOnce();
        Assert.False(demo.IsGameOver);
        Assert.Equal((6, 5), demo.Cells[0]);
        Assert.Equal(4, demo.Length);
    }

    [Fact]
    public void StepsFollowAccumulatedTimeNotFrames()
    {
        var d = new Driver();
        d.Demo.SetState(Straight, Heading.Right);
        d.Demo.SetApple((0, 0));

        d.Steps(23);
        Assert.Equal((5, 5), d.Demo.Cells[0]);
        d.Step();
        Assert.Equal((6, 5), d.Demo.Cells[0]);
        d.Steps(23);
        Assert.Equal((6, 5), d.Demo.Cells[0]);
        d.Step();
        Assert.Equal((7, 5), d.Demo.Cells[0]);

        var demo = Loaded();
        demo.SetState(Straight, Heading.Right);
        demo.SetApple((0, 0));
        demo.Update(0.2f, InputFrame.None);
        Assert.Equal((5, 5), demo.Cells[0]);
        demo.Update(0.2f, InputFrame.None);
        Assert.Equal((6, 5), demo.Cells[0]);
    }

    [Fact]
    public void DrawShowsThe2026CreditAndTheRotatedSprites()
    {
        var demo = Loaded();
        var commands = Drawn(demo);
        Assert.Contains(commands.OfType<TextCommand>(), t => t.Text == "Apples, growth and game over added in 2026");
        Assert.Contains(commands.OfType<TextCommand>(), t => t.Text == "Score: 0");

        var sprites = commands.OfType<TrianglesCommand>().Where(t => t.Texture != null).ToList();
        Assert.Equal("Dan/Snake/snakeHead", sprites[^1].Texture!.Name);
        Assert.Equal("Dan/Snake/apple", sprites[0].Texture!.Name);
        Assert.Contains(sprites, s => s.Texture!.Name == "Dan/Snake/snakeTail");
        Assert.Contains(sprites, s => s.Texture!.Name == "Dan/Snake/snakeMiddlePart1");
        Assert.All(sprites, s => Assert.StartsWith("Dan/Snake/", s.Texture!.Name));

        // Rotation follows the heading, clockwise from the art's facing right.
        Assert.Equal(0f, SnakeDemo.Rotation(Heading.Right));
        Assert.Equal(MathF.PI / 2f, SnakeDemo.Rotation(Heading.Down));
        Assert.Equal(MathF.PI, SnakeDemo.Rotation(Heading.Left));
        Assert.Equal(3f * MathF.PI / 2f, SnakeDemo.Rotation(Heading.Up));
    }

    [Fact]
    public void DemoSourceIsAsciiWithNoHostLibraryNames()
    {
        var dir = Path.Combine(HostBoundaryTests.RepoRoot(), "src", "XnaDemos", "Demos", "Dan", "Snake");
        var files = Directory.GetFiles(dir, "*.cs");
        Assert.Contains(files, f => f.EndsWith("SnakeDemo.cs", StringComparison.Ordinal));
        var qualified = new Regex(@"\b(Yak2D|MiniAudioEx)\.[A-Za-z]");
        foreach (var f in files)
        {
            var text = File.ReadAllText(f);
            Assert.All(text, c => Assert.True(c == '\n' || c == '\r' || (c >= ' ' && c <= '~'), $"{Path.GetFileName(f)}: char {(int)c}"));
            Assert.DoesNotMatch(qualified, text);
        }
    }
}
