using System.Drawing;
using XnaDemos.Demos.PhonoJack;
using XnaDemos.Framework;

namespace XnaDemos.Tests.PhonoJack;

/// <summary>The logo title, the start of the level, the music and the shell's Escape path.</summary>
public class PhonoJackTitleMusicTests
{
    private static readonly Size Virtual = new(1280, 720);
    private const float Dt = 1f / 60f;
    private const string Logo = "PhonoJack/screens/logoscreen";
    private const string Tiles = "PhonoJack/level/L1-BG1";
    private const string Sky = "PhonoJack/level/L1-BG2";

    private sealed class Rig
    {
        public PhonoJackDemo Demo { get; } = new();
        public FakeSound Sound { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1280, 720, 1280, 720);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                Sound, new Random(1), Virtual));
        }

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Demo.Update(Dt, _tracker.Step(Source, _box, Virtual));
        }

        public void Press(Key key)
        {
            Source.Keys.Add(key);
            Steps(1);
            Source.Keys.Remove(key);
        }

        public DrawRecorder Draw()
        {
            var rec = new DrawRecorder();
            Demo.Draw(rec);
            return rec;
        }

        public int Plays => Sound.Calls.Count(c => c == "Play " + PhonoJackDemo.MusicName);
    }

    private static TrianglesCommand[] Quads(DrawRecorder rec) => rec.Commands.OfType<TrianglesCommand>().ToArray();

    [Fact]
    public void LoadStartsOnTheTitleWithTheMusicLoadedLoopingAndNotPlaying()
    {
        var rig = new Rig();
        Assert.Equal(PhonoJackScreen.Title, rig.Demo.Screen);
        Assert.Equal("phonojack.music", PhonoJackDemo.MusicName);
        var load = Assert.Single(rig.Sound.Calls, c => c.StartsWith("Load ", StringComparison.Ordinal));
        Assert.Equal("Load phonojack.music PhonoJack/audio/menumusic3.wav True", load);
        Assert.DoesNotContain(rig.Sound.Calls, c => c.StartsWith("Play ", StringComparison.Ordinal));

        var quads = Quads(rig.Draw());
        var q = Assert.Single(quads);
        Assert.Equal(Logo, q.Texture!.Name);
        Assert.Equal(new System.Numerics.Vector2(0, 0), q.Vertices[0].Position);
        Assert.Equal((float)q.Texture.Width, q.Vertices[2].Position.X);
        Assert.Equal((float)q.Texture.Height, q.Vertices[2].Position.Y);
        Assert.DoesNotContain(quads, c => c.Texture?.Name == Tiles || c.Texture?.Name == Sky);
    }

    [Fact]
    public void TheTitleDoesNotRunTheLevel()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.Right); // would run the player in the level
        rig.Steps(200);
        Assert.Equal(PhonoJackScreen.Title, rig.Demo.Screen);
        Assert.Equal(400f, rig.Demo.Player.WorldX);
        Assert.Equal(400f, rig.Demo.Player.WorldY);
        Assert.Equal(0f, rig.Demo.Player.XSpeed);
        Assert.Empty(rig.Demo.Blimps);
        Assert.All(rig.Demo.Flamers, f => Assert.False(f.Updating));
        Assert.Empty(rig.Demo.Projectiles);
        Assert.Equal(0, rig.Demo.LevelUpdates);
        Assert.Equal(0, rig.Plays);
    }

    [Fact]
    public void EnterStartsTheLevel()
    {
        var rig = new Rig();
        rig.Press(Key.Enter);
        Assert.Equal(PhonoJackScreen.Level, rig.Demo.Screen);
        Assert.Equal(0, rig.Demo.LevelUpdates); // the switching step is not a level update
        rig.Steps(1);
        Assert.Equal(1, rig.Demo.LevelUpdates);
        var names = Quads(rig.Draw()).Select(c => c.Texture?.Name).ToList();
        Assert.DoesNotContain(Logo, names);
        Assert.Contains(Tiles, names);
    }

    [Fact]
    public void ALeftClickAlsoStartsTheLevel()
    {
        var rig = new Rig();
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(1);
        Assert.Equal(PhonoJackScreen.Level, rig.Demo.Screen);
    }

    [Fact]
    public void PadStartAlsoStartsTheLevelAndPadBackQuitsFromTheTitle()
    {
        var start = new Rig();
        start.Source.PadButtons.Add(PadButton.Start);
        start.Steps(1);
        Assert.Equal(PhonoJackScreen.Level, start.Demo.Screen);

        var back = new Rig();
        back.Source.PadButtons.Add(PadButton.Back);
        back.Steps(1);
        Assert.True(back.Demo.WantsExit); // screenSplash.cs:41
        Assert.Equal(PhonoJackScreen.Title, back.Demo.Screen);
    }

    [Fact]
    public void MusicPlaysOnceOnThe101stLevelUpdate()
    {
        var rig = new Rig();
        rig.Steps(150); // time on the title doesn't count
        Assert.Equal(0, rig.Plays);

        rig.Press(Key.Enter);
        rig.Steps(100);
        Assert.Equal(100, rig.Demo.LevelUpdates);
        Assert.Equal(0, rig.Plays);

        rig.Steps(1); // GameDirector.cs:162: waitcount > 100
        Assert.Equal(1, rig.Plays);

        rig.Steps(600);
        Assert.Equal(1, rig.Plays);
        Assert.Single(rig.Sound.Calls, c => c.StartsWith("Load ", StringComparison.Ordinal));
    }

    [Fact]
    public void EscapeInTheShellStopsAllSoundAndReturnsToTheMenu()
    {
        var sound = new FakeSound();
        var infos = DemoRegistry.Discover(typeof(PhonoJackDemo).Assembly).Where(d => d.Id == "phonojack").ToList();
        var shell = new LauncherShell(infos,
            (i, s) => new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                sound, new Random(1), s), sound);
        var input = new FakeInputSource();

        Assert.True(shell.TryLaunch("phonojack"));
        var demo = Assert.IsType<PhonoJackDemo>(shell.CurrentDemo);
        Assert.Equal(1, shell.Tick(Dt, input, 1280, 720)); // no keys: still the title
        Assert.Equal(PhonoJackScreen.Title, demo.Screen);

        input.Keys.Add(Key.Enter);
        Assert.Equal(1, shell.Tick(Dt, input, 1280, 720));
        Assert.Equal(PhonoJackScreen.Level, demo.Screen);
        Assert.Equal(ShellState.Running, shell.State);

        input.Keys.Clear();
        input.Keys.Add(Key.Escape);
        shell.Tick(Dt, input, 1280, 720);

        Assert.Equal(ShellState.Menu, shell.State);
        Assert.Null(shell.CurrentDemo);
        Assert.Equal(1, sound.StopAllCount);
        Assert.Empty(demo.Flamers); // Unload cleared them
    }
}
