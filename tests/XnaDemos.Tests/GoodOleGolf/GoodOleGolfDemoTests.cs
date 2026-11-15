using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.GoodOleGolf;
using XnaDemos.Framework;

namespace XnaDemos.Tests.GoodOleGolf;

public class GoodOleGolfDemoTests
{
    private static readonly Size Virtual = new(800, 480);
    private const float Dt = 1f / 60f;

    private sealed class Rig
    {
        public GoodOleGolfDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(800, 480, 800, 480);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(1), Virtual));
        }

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Demo.Update(Dt, _tracker.Step(Source, _box, Virtual));
        }

        /// <summary>Press and release the left button at <paramref name="at"/> over two steps.</summary>
        public void Click(Vector2 at)
        {
            Source.MousePosition = at;
            Source.MouseButtons.Add(MouseButton.Left);
            Steps(1);
            Source.MouseButtons.Remove(MouseButton.Left);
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
    public void RegisteredWithTheLauncherDetails()
    {
        var demos = DemoRegistry.Discover(typeof(GoodOleGolfDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "good-ole-golf");
        Assert.Equal(typeof(GoodOleGolfDemo), info.Type);
        Assert.Equal("Good Ole Golf", info.Attribute.Title);
        Assert.Equal(DemoSections.Demos, info.Attribute.Section);
        Assert.Equal(40, info.Attribute.Order);
        Assert.Equal(2011, info.Attribute.Year);
        Assert.Equal(800, info.Attribute.Width);
        Assert.Equal(480, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
    }

    [Fact]
    public void PortedConstantsMatchTheOriginal()
    {
        Assert.Equal(4, GoodOleGolfDemo.NumberOfLevels);        // Game1.cs:33
        Assert.Equal(5000, GoodOleGolfDemo.SplashScreenTime);   // Game1.cs:60
        Assert.Equal(0.8f, GoodOleGolfDemo.GolferScale);        // Game1.cs:88
        Assert.Equal(577f, GoodOleGolfDemo.PlayLeft);           // Game1.cs:202
        Assert.Equal(199f, GoodOleGolfDemo.PlayTop);
        Assert.Equal(750f, GoodOleGolfDemo.PlayRight);
        Assert.Equal(354f, GoodOleGolfDemo.PlayBottom);
        Assert.Equal(new Vector2(44, 431), GolfLevel.Tee);      // Game1.cs:138-147
    }

    [Fact]
    public void SplashMovesOnAfterFiveSeconds()
    {
        var rig = new Rig();
        // 16 ms per step: 312 steps = 4992 ms, still splash; one more passes 5000.
        rig.Steps(312);
        Assert.Equal(GolfProgramState.SplashScreen, rig.Demo.ProgramState);
        rig.Steps(2);
        Assert.Equal(GolfProgramState.Menu, rig.Demo.ProgramState);
    }

    [Fact]
    public void MenuIgnoresClicksOutsidePlay()
    {
        var rig = new Rig();
        rig.Click(new Vector2(10, 10));
        Assert.Equal(GolfProgramState.Menu, rig.Demo.ProgramState);
        rig.Click(new Vector2(500, 270));
        Assert.Equal(GolfProgramState.Menu, rig.Demo.ProgramState);
    }

    [Fact]
    public void A3_WaterHazardAddsAShotAndReTees()
    {
        var rig = new Rig();
        var (l, x, y) = GolfBallTests.FindPixel(GolfColours.WaterBlue);
        rig.Demo.StartLevel(l);
        int shots0 = rig.Demo.Levels[l].NumberOfShots;
        rig.Demo.PlaceBall(GolfBallTests.CentreLeftOf(x, y));
        Assert.Equal(GolfGameState.BallInMotion, rig.Demo.GameState);

        rig.Steps(2);   // the ball update sets the flag, the next step sees it
        Assert.Equal(GolfGameState.WaterHazard, rig.Demo.GameState);
        var text = rig.Draw().Commands.OfType<TextCommand>().Select(t => t.Text).ToList();
        Assert.Contains("Water Hazard!", text);

        rig.Tap(Key.Enter);
        Assert.Equal(GolfGameState.ViewingLevel, rig.Demo.GameState);
        Assert.Equal(shots0 + 1, rig.Demo.Levels[l].NumberOfShots);
        Assert.Equal(l, rig.Demo.CurrentLevel);
        Assert.Equal(new Vector2(44, 431), rig.Demo.Ball!.Position);
        Assert.False(rig.Demo.Ball.HitWaterHazard);
    }

    [Fact]
    public void A3_HolePixelCompletesTheHole()
    {
        var rig = new Rig();
        var (l, x, y) = GolfBallTests.FindPixel(GolfColours.HoleGreen);
        rig.Demo.StartLevel(l);
        rig.Demo.PlaceBall(GolfBallTests.CentreLeftOf(x, y));
        rig.Steps(2);
        Assert.Equal(GolfGameState.LevelComplete, rig.Demo.GameState);
        var text = rig.Draw().Commands.OfType<TextCommand>().Select(t => t.Text).ToList();
        Assert.Contains(text, t => t.StartsWith("Hole Complete in ", StringComparison.Ordinal));
    }

    [Fact]
    public void A4_ScriptedPlaythroughShowsTheShotTotal()
    {
        var rig = new Rig();
        Assert.Equal(GolfProgramState.SplashScreen, rig.Demo.ProgramState);

        rig.Click(new Vector2(400, 240));
        Assert.Equal(GolfProgramState.Menu, rig.Demo.ProgramState);

        rig.Click(new Vector2(660, 270));
        Assert.Equal(GolfProgramState.Game, rig.Demo.ProgramState);
        Assert.Equal(GolfGameState.ViewingLevel, rig.Demo.GameState);
        Assert.Equal(0, rig.Demo.CurrentLevel);
        Assert.NotNull(rig.Demo.Ball);

        for (int hole = 0; hole < 4; hole++)
        {
            Assert.Equal(GolfProgramState.Game, rig.Demo.ProgramState);
            Assert.Equal(hole, rig.Demo.CurrentLevel);
            rig.Demo.ForceHoleComplete(hole + 1);
            Assert.Equal(GolfGameState.LevelComplete, rig.Demo.GameState);
            rig.Tap(Key.Enter);
        }

        Assert.Equal(GolfProgramState.EndGame, rig.Demo.ProgramState);
        var texts = rig.Draw().Commands.OfType<TextCommand>().Select(t => t.Text).ToList();
        Assert.Contains("10 shots for 4 holes", texts);

        rig.Tap(Key.Enter);
        Assert.Equal(GolfProgramState.SplashScreen, rig.Demo.ProgramState);
    }

    [Fact]
    public void SpaceTeesOffAndAHeldDragSwingLaunchesTheBall()
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        rig.Tap(Key.Space);
        Assert.Equal(GolfGameState.NormalSwing, rig.Demo.GameState);

        rig.Source.MousePosition = new Vector2(400, 300);
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(1);
        rig.Source.MousePosition = new Vector2(440, 270);
        rig.Steps(30);
        rig.Source.MouseButtons.Remove(MouseButton.Left);

        int guard = 0;
        while (rig.Demo.GameState == GolfGameState.NormalSwing && guard++ < 200) rig.Steps(1);
        Assert.Equal(GolfGameState.BallInMotion, rig.Demo.GameState);
        Assert.Equal(1, rig.Demo.Levels[0].NumberOfShots);
        rig.Steps(10);
        Assert.NotEqual(new Vector2(44, 431), rig.Demo.Ball!.Position);
        Assert.Equal(rig.Demo.Ball.Position, rig.Demo.ViewFocus);
    }

    [Fact]
    public void ClickTeesOffButADragOnlyPans()
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        var focus0 = rig.Demo.ViewFocus;

        rig.Source.MousePosition = new Vector2(400, 240);
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(1);
        rig.Source.MousePosition = new Vector2(300, 240);   // drag left 100 px: view moves right
        rig.Steps(1);
        rig.Source.MouseButtons.Remove(MouseButton.Left);
        rig.Steps(1);
        Assert.Equal(GolfGameState.ViewingLevel, rig.Demo.GameState);
        Assert.Equal(focus0.X + 100f, rig.Demo.ViewFocus.X, 0.001f);

        rig.Click(new Vector2(300, 240));
        Assert.Equal(GolfGameState.NormalSwing, rig.Demo.GameState);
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
    public void GameViewIsCentredOnTheViewFocus()
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        var rec = rig.Draw();
        var level = rec.Commands.OfType<TrianglesCommand>().Single(c => c.Texture?.Name == "GoodOleGolf/Levels/level0");
        // Level drawn at (0,0) and translated by (400 - focus.X, 240 - focus.Y) (Game1.cs:484).
        var f = rig.Demo.ViewFocus;
        Assert.Equal(400f - f.X, level.Vertices[0].Position.X, 0.001f);
        Assert.Equal(240f - f.Y, level.Vertices[0].Position.Y, 0.001f);
        var ball = rec.Commands.OfType<TrianglesCommand>().Single(c => c.Texture?.Name == "GoodOleGolf/ball");
        Assert.Equal(400f + (int)(44 - 3) - 44, ball.Vertices[0].Position.X, 0.001f);
    }

    [Fact]
    public void EveryTexturedDrawUsesAGoodOleGolfAsset()
    {
        var rig = new Rig();
        var names = new HashSet<string>();
        void Collect() =>
            names.UnionWith(rig.Draw().Commands.OfType<TrianglesCommand>().Where(c => c.Texture != null).Select(c => c.Texture!.Name));

        Collect();                              // splash
        rig.Click(new Vector2(400, 240));
        Collect();                              // menu
        rig.Click(new Vector2(660, 270));
        Collect();                              // viewing
        rig.Tap(Key.Space);
        rig.Source.MousePosition = new Vector2(400, 300);
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(10);
        Collect();                              // swing with golfer and power bar
        rig.Source.MouseButtons.Remove(MouseButton.Left);
        for (int i = 0; i < 4; i++)
        {
            rig.Demo.ForceHoleComplete(1);
            rig.Tap(Key.Enter);
        }
        Collect();                              // end screen

        Assert.NotEmpty(names);
        Assert.All(names, n => Assert.StartsWith("GoodOleGolf/", n));
        foreach (var n in new[] { "splashscreen", "menuscreen", "endgamescreen", "Levels/level0", "ball", "golfer_body", "golfer_armsandstick", "pixel" })
            Assert.Contains("GoodOleGolf/" + n, names);

        // Every recorded text is printable ASCII.
        Assert.All(rig.Draw().Commands.OfType<TextCommand>(), t => Assert.All(t.Text, c => Assert.InRange(c, ' ', '~')));
    }
}
