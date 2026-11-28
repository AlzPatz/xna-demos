using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.GrappleGranny;
using XnaDemos.Framework;

namespace XnaDemos.Tests.GrappleGranny;

public class GrappleGrannyTests
{
    private const float Dt = 1f / 30f;
    private static readonly Size Virtual = new(800, 480);

    private static GrappleGrannyDemo Loaded()
    {
        var demo = new GrappleGrannyDemo();
        demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
            new FakeSound(), new Random(1), Virtual));
        return demo;
    }

    /// <summary>A loaded demo driven one fixed step at a time through the real InputTracker.</summary>
    private sealed class Driver
    {
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(800, 480, 800, 480);

        public GrappleGrannyDemo Demo { get; } = Loaded();
        public FakeInputSource Src { get; } = new();

        public void Step() => Demo.Update(Dt, _tracker.Step(Src, _box, Virtual));

        /// <summary>One update of an arbitrary length (no float drift from summing many steps).</summary>
        public void Step(float dt) => Demo.Update(dt, _tracker.Step(Src, _box, Virtual));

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

        public void Click(float x, float y)
        {
            MoveTo(x, y);
            Press();
            Release();
        }

        public List<string> DrawnText()
        {
            var rec = new DrawRecorder();
            Demo.Draw(rec);
            return rec.Commands.OfType<TextCommand>().Select(t => t.Text).ToList();
        }
    }

    private static LevelMask SyntheticMask(Colour block, int x0, int y0, int x1, int y1)
    {
        var rgba = new byte[800 * 480 * 4];
        for (int y = 0; y < 480; y++)
        {
            for (int x = 0; x < 800; x++)
            {
                var c = x >= x0 && x <= x1 && y >= y0 && y <= y1 ? block : LevelMask.ClearSpace;
                int i = (y * 800 + x) * 4;
                rgba[i] = c.R;
                rgba[i + 1] = c.G;
                rgba[i + 2] = c.B;
                rgba[i + 3] = c.A;
            }
        }
        return new LevelMask(new Image(800, 480, rgba));
    }

    /// <summary>
    /// First pixel (row-major) of <paramref name="colour"/> in the level whose box
    /// [x-left, x+right] x [y-up, y+down] is on screen and holds no red.
    /// </summary>
    private static Point? FindPixel(LevelMask mask, Colour colour, int left, int right, int up, int down, bool noRed)
    {
        for (int y = up; y < 480 - down; y++)
        {
            for (int x = left; x < 800 - right; x++)
            {
                if (mask.At(x, y) != colour) continue;
                if (noRed && BoxHasRed(mask, x - left, y - up, x + right, y + down)) continue;
                return new Point(x, y);
            }
        }
        return null;
    }

    private static bool BoxHasRed(LevelMask mask, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (mask.At(x, y) == LevelMask.Red) return true;
        return false;
    }

    /// <summary>Granny's centre such that her angle-0 edge sample (+9, 0) lands inside pixel p.</summary>
    private static Vector2 OnPixel(Point p) => new(p.X - Granny.Radius + 0.5f, p.Y + 0.5f);

    // ---- registry and text ----

    [Fact]
    public void RegistryFindsGrappleGrannyWithItsSettings()
    {
        var demos = DemoRegistry.Discover(typeof(GrappleGrannyDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "grapple-granny");
        Assert.Equal(typeof(GrappleGrannyDemo), info.Type);
        Assert.Equal("Grapple Granny", info.Attribute.Title);
        Assert.Equal(DemoSections.Demos, info.Attribute.Section);
        Assert.Equal(20, info.Attribute.Order); // after PhonoJack (operator, 2026-11-28)
        Assert.Equal(2011, info.Attribute.Year);
        Assert.Equal(800, info.Attribute.Width);
        Assert.Equal(480, info.Attribute.Height);
        Assert.Equal(30, info.Attribute.StepHz);
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.False(new GrappleGrannyDemo().WantsExit);
    }

    [Fact]
    public void MenuDrawsTheControlsLineInAscii()
    {
        var d = new Driver();
        d.Click(400, 240);
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);

        Assert.All(GrappleGrannyDemo.ControlsLine, c => Assert.InRange(c, ' ', '~'));
        var text = d.DrawnText();
        // Recorded text is sanitised; equality with the source proves nothing was replaced by '?'.
        Assert.Contains(GrappleGrannyDemo.ControlsLine, text);
        foreach (var word in new[] { "drag+release", "LMB", "RMB/G", "Space/P", "Enter" })
            Assert.Contains(word, GrappleGrannyDemo.ControlsLine);
    }

    /// <summary>Alpha of the menu's controls text and its backing rect; null when not drawn.</summary>
    private static (byte? Text, byte? Backing) ControlsStripAlpha(GrappleGrannyDemo demo)
    {
        var rec = new DrawRecorder();
        demo.Draw(rec);
        var text = rec.Commands.OfType<TextCommand>()
            .Where(t => t.Text == GrappleGrannyDemo.ControlsLine && t.Position == new Vector2(400, 460))
            .Select(t => (byte?)t.Colour.A).SingleOrDefault();
        var backing = rec.Commands.OfType<TrianglesCommand>()
            .Where(c => c.Texture == null && c.Vertices.Length == 4 && c.Vertices[0].Position == new Vector2(0, 456)
                        && c.Vertices[2].Position == new Vector2(800, 480))
            .Select(c => (byte?)c.Vertices[0].Colour.A).SingleOrDefault();
        return (text, backing);
    }

    [Fact]
    public void MenuControlsStripFadesOutAfterTenSeconds()
    {
        Assert.Equal(10f, GrappleGrannyDemo.ControlsStripShowSeconds);
        Assert.Equal(1f, GrappleGrannyDemo.ControlsStripFadeSeconds);

        var d = new Driver();
        d.MoveTo(400, 240);
        d.Press();                               // splash -> menu; the menu timer starts at 0
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);
        Assert.Equal(((byte?)255, (byte?)160), ControlsStripAlpha(d.Demo));

        d.Release();                             // 1/30 s
        Assert.Equal(((byte?)255, (byte?)160), ControlsStripAlpha(d.Demo));

        d.Step(9.9f - Dt);                       // 9.9 s
        Assert.Equal(((byte?)255, (byte?)160), ControlsStripAlpha(d.Demo));

        d.Step(0.6f);                            // 10.5 s: half way through the fade
        var half = ControlsStripAlpha(d.Demo);
        Assert.InRange(half.Text!.Value, (byte)125, (byte)130);    // 255 / 2 = 127.5
        Assert.InRange(half.Backing!.Value, (byte)78, (byte)82);   // 160 / 2 = 80

        d.Step(0.6f);                            // 11.1 s: gone, the menu art is untouched
        Assert.Equal(((byte?)null, (byte?)null), ControlsStripAlpha(d.Demo));
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);
    }

    [Fact]
    public void MenuControlsStripShowsAgainAfterTheGame()
    {
        var d = new Driver();
        d.Click(400, 240);
        d.Step(20f);
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);
        Assert.Equal(((byte?)null, (byte?)null), ControlsStripAlpha(d.Demo));

        d.Click(660, 270);                       // PLAY
        Assert.Equal(ProgramState.Game, d.Demo.ProgramState);
        d.Demo.PlaceGranny(d.Demo.Levels.Length - 1, new Vector2(400, 100));
        d.Demo.Granny!.ReachedEndOfLevel = true;
        d.Step();
        Assert.Equal(GameState.LevelComplete, d.Demo.GameState);
        d.Click(400, 240);                       // last level done -> end screen
        Assert.Equal(ProgramState.EndGame, d.Demo.ProgramState);
        d.Click(400, 240);                       // end screen -> splash
        Assert.Equal(ProgramState.Splash, d.Demo.ProgramState);
        d.Click(400, 240);                       // splash -> menu
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);

        Assert.Equal(((byte?)255, (byte?)160), ControlsStripAlpha(d.Demo));
    }

    [Fact]
    public void EveryDrawnStringIsPrintableAscii()
    {
        var all = new List<string>();
        var d = new Driver();
        all.AddRange(d.DrawnText());                 // splash
        d.Click(400, 240);
        all.AddRange(d.DrawnText());                 // menu
        d.Click(660, 270);
        d.MoveTo(400, 240);
        d.Press();
        d.MoveTo(350, 260);
        d.Step();
        all.AddRange(d.DrawnText());                 // launch with the aim crosses
        Assert.Contains(all, t => t.StartsWith("Level :1, Attempt :0, Time :0.00s", StringComparison.Ordinal));

        var red = FindPixel(d.Demo.Levels[1].Mask, LevelMask.Red, 19, 2, 11, 11, noRed: false)!.Value;
        d.Demo.PlaceGranny(1, OnPixel(red));
        d.Release();
        d.Step();
        Assert.Equal(GameState.Dead, d.Demo.GameState);
        all.AddRange(d.DrawnText());                 // dead
        Assert.Contains("Granny is down!", all);

        var green = FindPixel(d.Demo.Levels[8].Mask, LevelMask.Green, 19, 2, 11, 11, noRed: true)!.Value;
        d.Demo.PlaceGranny(8, OnPixel(green));
        d.Step();
        d.Step();
        Assert.Equal(GameState.LevelComplete, d.Demo.GameState);
        all.AddRange(d.DrawnText());                 // level complete
        d.Click(400, 240);
        Assert.Equal(ProgramState.EndGame, d.Demo.ProgramState);
        all.AddRange(d.DrawnText());                 // end screen
        Assert.Contains(all, t => t.StartsWith("Total Time : ", StringComparison.Ordinal));
        Assert.Contains(all, t => t.EndsWith(" attempts for 9 levels", StringComparison.Ordinal));

        Assert.All(all, t => Assert.All(t, c => Assert.InRange(c, ' ', '~')));
        Assert.All(all, t => Assert.DoesNotContain("?", t));
    }

    // ---- 1. levels load and classify ----

    [Fact]
    public void LevelsLoadAndClassify()
    {
        var demo = Loaded();
        Assert.Equal(9, demo.Levels.Length);

        var colours = new[] { LevelMask.ClearSpace, LevelMask.Grey, LevelMask.Blue, LevelMask.Yellow, LevelMask.Red, LevelMask.Green };
        var found = new Dictionary<Colour, (int Level, int X, int Y)>();

        for (int i = 0; i < 9; i++)
        {
            var level = demo.Levels[i];
            Assert.Equal(800, level.Mask.Width);
            Assert.Equal(480, level.Mask.Height);
            Assert.Equal(LevelTable.Table[i].Start, level.Start);
            Assert.Equal(MaskClass.Clear, level.Mask.Classify((int)level.Start.X, (int)level.Start.Y));

            bool goal = false;
            for (int y = 0; y < 480; y++)
            {
                for (int x = 0; x < 800; x++)
                {
                    var c = level.Mask.At(x, y);
                    if (c == LevelMask.Green) goal = true;
                    foreach (var want in colours)
                        if (c == want && !found.ContainsKey(want)) found[want] = (i, x, y);
                }
            }
            Assert.True(goal, $"level{i} has no goal (green) pixel");
        }

        var expected = new Dictionary<Colour, MaskClass>
        {
            [LevelMask.ClearSpace] = MaskClass.Clear,
            [LevelMask.Grey] = MaskClass.Solid,
            [LevelMask.Blue] = MaskClass.Solid,
            [LevelMask.Yellow] = MaskClass.Bouncy,
            [LevelMask.Red] = MaskClass.Kill,
            [LevelMask.Green] = MaskClass.Goal,
        };

        // The nine shipped PNGs, looked at by eye, have no blue; blue is required only if present
        // and is also checked on a synthetic mask below.
        foreach (var colour in colours)
        {
            if (colour == LevelMask.Blue && !found.ContainsKey(colour)) continue;
            Assert.True(found.ContainsKey(colour), $"no pixel of {colour} in any level");
            var (l, x, y) = found[colour];
            Assert.Equal(expected[colour], demo.Levels[l].Mask.Classify(x, y));
        }

        var blue = SyntheticMask(LevelMask.Blue, 10, 10, 10, 10);
        Assert.Equal(MaskClass.Solid, blue.Classify(10, 10));
        Assert.Equal(MaskClass.Clear, blue.Classify(11, 10));

        // Exact equality: the framework's XNA Green (0,128,0) and a translucent grey are not level colours.
        Assert.Equal(MaskClass.Other, LevelMask.ClassOf(Colour.Green));
        Assert.Equal(MaskClass.Other, LevelMask.ClassOf(new Colour(128, 128, 128, 254)));

        Assert.True(LevelMask.IsGrappleable(LevelMask.Grey));
        Assert.True(LevelMask.IsGrappleable(LevelMask.Blue));
        Assert.True(LevelMask.IsGrappleable(LevelMask.Green));
        Assert.False(LevelMask.IsGrappleable(LevelMask.Red));
        Assert.False(LevelMask.IsGrappleable(LevelMask.Yellow));
        Assert.False(LevelMask.IsGrappleable(LevelMask.ClearSpace));
    }

    // ---- 2. a fixed launch is deterministic and ends in a defined state ----

    private static (List<Vector2> Path, GameState End) RunFixedLaunch(int steps)
    {
        var d = new Driver();
        d.Click(400, 240);                       // splash -> menu
        d.Click(660, 270);                       // PLAY -> level 1 (index 0), Launch
        Assert.Equal(GameState.Launch, d.Demo.GameState);
        Assert.Equal(0, d.Demo.CurrentLevel);

        d.MoveTo(400, 240);
        d.Press();                               // launcher start point
        d.MoveTo(300, 290);
        d.Step();                                // drag back-left: aims up-right
        d.Release();                             // fire
        Assert.Equal(GameState.Playing, d.Demo.GameState);

        var path = new List<Vector2>(steps);
        for (int i = 0; i < steps; i++)
        {
            d.Step();
            path.Add(d.Demo.Granny!.Position);
        }
        return (path, d.Demo.GameState);
    }

    [Fact]
    public void LaunchIsDeterministic()
    {
        // 300 steps = 10 s at 30 Hz.
        const int n = 300;
        var a = RunFixedLaunch(n);
        var b = RunFixedLaunch(n);

        Assert.Equal(a.Path, b.Path);            // bit-identical positions every step
        Assert.Equal(a.End, b.End);
        Assert.NotEqual(a.Path[0], a.Path[^1]);  // she actually moved

        if (a.End == GameState.Playing)
        {
            float moved = (a.Path[^1] - a.Path[^31]).Length();
            Assert.True(moved < 2f, $"still playing after {n} steps but moved {moved} px in the last 30");
        }
        else
        {
            Assert.Contains(a.End, new[] { GameState.Dead, GameState.LevelComplete });
        }
    }

    // ---- 3. red kills, green completes, level 9 reaches the end screen ----

    [Fact]
    public void RedKillsGreenCompletes()
    {
        var d = new Driver();

        // Red: any level, with Granny's whole circle on screen so it is the red that kills.
        Point? red = null;
        int redLevel = -1;
        for (int i = 0; i < 9 && red == null; i++)
        {
            red = FindPixel(d.Demo.Levels[i].Mask, LevelMask.Red, 19, 2, 11, 11, noRed: false);
            redLevel = i;
        }
        Assert.NotNull(red);
        d.Demo.PlaceGranny(redLevel, OnPixel(red!.Value));
        d.Step();                                // Granny.Update sees red
        Assert.False(d.Demo.Granny!.Alive);
        d.Step();                                // Game1 checks alive at the top of the next step
        Assert.Equal(GameState.Dead, d.Demo.GameState);

        int tries = d.Demo.Levels[redLevel].NumberOfTries;
        d.Click(400, 240);                       // restart
        Assert.Equal(GameState.Launch, d.Demo.GameState);
        Assert.Equal(tries + 1, d.Demo.Levels[redLevel].NumberOfTries);
        Assert.Equal(d.Demo.Levels[redLevel].Start, d.Demo.Granny!.Position);

        // Green on level 1 (index 0), away from red.
        var green0 = FindPixel(d.Demo.Levels[0].Mask, LevelMask.Green, 19, 2, 11, 11, noRed: true);
        Assert.NotNull(green0);
        d.Demo.PlaceGranny(0, OnPixel(green0!.Value));
        d.Step();
        Assert.True(d.Demo.Granny!.ReachedEndOfLevel);
        d.Step();
        Assert.Equal(GameState.LevelComplete, d.Demo.GameState);

        d.Click(400, 240);                       // continue; the release step starts the level
        Assert.Equal(ProgramState.Game, d.Demo.ProgramState);
        Assert.Equal(1, d.Demo.CurrentLevel);
        Assert.Equal(GameState.Launch, d.Demo.GameState);
        Assert.Equal(d.Demo.Levels[1].Start, d.Demo.Granny!.Position);

        // Green on level 9 (index 8): continue reaches the end screen.
        var green8 = FindPixel(d.Demo.Levels[8].Mask, LevelMask.Green, 19, 2, 11, 11, noRed: true);
        Assert.NotNull(green8);
        d.Demo.PlaceGranny(8, OnPixel(green8!.Value));
        d.Step();
        d.Step();
        Assert.Equal(GameState.LevelComplete, d.Demo.GameState);
        d.Click(400, 240);
        Assert.Equal(ProgramState.EndGame, d.Demo.ProgramState);

        d.MoveTo(0, 0);
        d.Src.Keys.Add(Key.Enter);               // Enter continues too: end screen -> splash
        d.Step();
        Assert.Equal(ProgramState.Splash, d.Demo.ProgramState);
    }

    // ---- 4. the rope attaches only to grey, blue or green ----

    [Fact]
    public void RopeAttachOrRefuse()
    {
        var from = new Vector2(400, 300);
        var aim = new Vector2(400, 100);

        foreach (var colour in new[] { LevelMask.Grey, LevelMask.Blue, LevelMask.Green })
        {
            var mask = SyntheticMask(colour, 350, 50, 450, 80);
            var hook = new GrapplingHook(from, from, aim, mask, followCamera: false);
            Assert.False(hook.Failed, $"{colour} should be grappleable");
            Assert.Equal(colour, mask.At((int)hook.AttachPoint.X, (int)hook.AttachPoint.Y));
            Assert.True((hook.AttachPoint - new Vector2(400, 80)).Length() < 1e-3f, $"attached at {hook.AttachPoint}");
            Assert.True(hook.NumSegments > 0);
            Assert.Equal(hook.NumSegments, hook.Segments.Length);
            Assert.Equal(220f / hook.NumSegments, hook.RestLength, 3);
        }

        foreach (var colour in new[] { LevelMask.Red, LevelMask.Yellow })
        {
            var mask = SyntheticMask(colour, 350, 50, 450, 80);
            var hook = new GrapplingHook(from, from, aim, mask, followCamera: false);
            Assert.True(hook.Failed, $"{colour} must not be grappleable");
            Assert.Empty(hook.Segments);
        }

        // Follow camera: the aim is measured from the screen centre, not from Granny.
        var grey = SyntheticMask(LevelMask.Grey, 350, 50, 450, 80);
        var follow = new GrapplingHook(from, from, new Vector2(400, 0), grey, followCamera: true);
        Assert.False(follow.Failed);
        Assert.True((follow.AttachPoint - new Vector2(400, 80)).Length() < 1e-3f, $"attached at {follow.AttachPoint}");
    }

    // ---- 5. the Verlet rope keeps its length ----

    [Fact]
    public void VerletRopeHolds()
    {
        var mask = SyntheticMask(LevelMask.Grey, 0, 0, 799, 20);
        var start = new Vector2(450, 100);
        var granny = new Granny(start.X, start.Y) { PositionLast = start };

        Assert.True(granny.TryStartGrapple(new Vector2(400, 10), mask, followCamera: false));
        granny.State = GrannyState.Grapple;
        granny.IsGrappling = true;
        var hook = granny.Grapple!;
        float ropeLength = (hook.AttachPoint - start).Length();
        Assert.InRange(ropeLength, 85f, 105f);

        for (int step = 0; step < 60; step++) // 2 s at 30 Hz
        {
            granny.Update(Dt, mask);
            Assert.True(granny.Alive);
        }

        Assert.Equal(GrannyState.Grapple, granny.State);
        Assert.True((granny.Position - start).Length() > 1f, "Granny should have swung");
        Assert.Equal(hook.AttachPoint, hook.Segments[0].PositionCurrent);
        float rest = hook.RestLength;
        for (int i = 1; i < hook.NumSegments; i++)
        {
            float dist = (hook.Segments[i].PositionCurrent - hook.Segments[i - 1].PositionCurrent).Length();
            Assert.True(dist <= 1.05f * rest, $"segment {i} is {dist} px, rest {rest} px");
        }
    }

    // ---- 6. menu clicks start the game ----

    [Fact]
    public void MenuPlayClick()
    {
        var d = new Driver();
        Assert.Equal(ProgramState.Splash, d.Demo.ProgramState);
        d.Click(400, 240);
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);

        d.Click(100, 100);                       // outside both buttons
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);

        d.Click(660, 270);                       // PLAY
        Assert.Equal(ProgramState.Game, d.Demo.ProgramState);
        Assert.Equal(0, d.Demo.CurrentLevel);
        Assert.Equal(GameState.Launch, d.Demo.GameState);
        Assert.Equal(ControlScheme.Play, d.Demo.Scheme);
        Assert.False(d.Demo.FollowCamera);
        Assert.All(d.Demo.Levels, l => Assert.Equal(0, l.NumberOfTries));

        var n = new Driver();
        n.Click(400, 240);
        n.Click(660, 410);                       // NEW CONTROLS
        Assert.Equal(ProgramState.Game, n.Demo.ProgramState);
        Assert.Equal(0, n.Demo.CurrentLevel);
        Assert.Equal(GameState.Launch, n.Demo.GameState);
        Assert.Equal(ControlScheme.NewControls, n.Demo.Scheme);
        Assert.True(n.Demo.FollowCamera);

        // Follow camera: the level is drawn translated so Granny sits at the screen centre.
        var rec = new DrawRecorder();
        n.Demo.Draw(rec);
        var level = rec.Commands.OfType<TrianglesCommand>().First(c => c.Texture?.Name == "GrappleGranny/levels/level0");
        var start = n.Demo.Levels[0].Start;
        Assert.Equal(new Vector2(400 - start.X, 240 - start.Y), level.Vertices[0].Position);
    }

    [Fact]
    public void SplashTimesOutAfterFiveSeconds()
    {
        var d = new Driver();
        // 33 whole ms per step (legacy Game1.cs:236): 151 steps = 4983 ms, 152 = 5016 ms > 5000.
        for (int i = 0; i < 151; i++) d.Step();
        Assert.Equal(ProgramState.Splash, d.Demo.ProgramState);
        d.Step();
        Assert.Equal(ProgramState.Menu, d.Demo.ProgramState);
    }

    [Fact]
    public void PlaySchemeHeldKeysPickGlideAndParachute()
    {
        var d = new Driver();
        var mask = d.Demo.Levels[0].Mask;
        d.Demo.PlaceGranny(0, new Vector2(400, 100));
        Assert.Equal(MaskClass.Clear, mask.Classify(400, 100));

        d.Src.Keys.Add(Key.G);
        d.Step();
        Assert.Equal(GrannyState.Glide, d.Demo.Granny!.State);

        d.Src.Keys.Add(Key.Space);               // 3 fingers win over 2
        d.Step();
        Assert.Equal(GrannyState.Parachute, d.Demo.Granny!.State);

        d.Src.Keys.Clear();
        d.Step();
        Assert.Equal(GrannyState.Freefall, d.Demo.Granny!.State);

        d.Src.MouseButtons.Add(MouseButton.Right);
        d.Step();
        Assert.Equal(GrannyState.Glide, d.Demo.Granny!.State);
        d.Src.MouseButtons.Clear();
        d.Step();
        Assert.Equal(GrannyState.Freefall, d.Demo.Granny!.State);
    }
}
