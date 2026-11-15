using System.Drawing;
using System.Text.RegularExpressions;
using XnaDemos.Demos.PhonoJack;
using XnaDemos.Framework;

namespace XnaDemos.Tests.PhonoJack;

/// <summary>
/// The Flamers: spawn points, constants, the fire timing on a synthetic floor and in the real
/// level, and how they are drawn. Expected values are typed in again from the legacy sources.
/// </summary>
public class PhonoJackFlamerTests
{
    private static readonly Size Virtual = new(1280, 720);
    private const float Dt = 1f / 60f;
    private const string Tiles = "PhonoJack/level/L1-BG1";
    private const string FlamerSprites = "PhonoJack/sprites/flamer/Flamer";
    private const string PlayerSprites = "PhonoJack/sprites/phonojack/";
    private const string Fireball = "PhonoJack/sprites/flamer/Fireball_55x25";
    private const string LegacyObjects = "legacy/PhonoJack/Beat/Content/ConfigFiles/GameLevels/Platformer/LevelData/SimpleLevelObjects.xml";

    // Synthetic world (the PhonoJackPlayerTests floor).
    private const int WorldW = 20000, WorldH = 2000;
    private const float FloorY = 1000f;
    private const uint Clear = 0x00FFFFFF, Solid = 0xFF000000, OffGrid = 1;
    private static bool Outside(float x, float y) => x < 0 || y < 0 || x >= WorldW || y >= WorldH;
    private static uint Floor(float x, float y) => Outside(x, y) ? OffGrid : y >= FloorY ? Solid : Clear;

    /// <summary>Feet probe row (centre + 115/2 - 6) on the last clear row above the floor.</summary>
    private static readonly float StandY = FloorY - 1f - ((115 / 2) - 6);

    /// <summary>Next(max) answers whatever the function says; the Flamer only calls Next(int).</summary>
    private sealed class FixedRandom : Random
    {
        private readonly Func<int, int> _answer;
        public int Calls { get; private set; }
        public FixedRandom(Func<int, int> answer) { _answer = answer; }
        public override int Next(int maxValue)
        {
            Calls++;
            return _answer(maxValue);
        }
    }

    private sealed class Rig
    {
        public PhonoJackDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1280, 720, 1280, 720);

        public Rig(Random random)
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), random, Virtual));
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

    private static PhonoJackDemo Loaded(Random random)
    {
        var demo = new PhonoJackDemo();
        demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
            new FakeSound(), random, Virtual));
        return demo;
    }

    [Fact]
    public void FlamersSpawnAtTheXmlPointsPlusTheStrayOne()
    {
        // SimpleLevelObjects.xml:9-10.
        Assert.Equal(new[] { (400f, 400f), (500f, 400f) }, PhonoJackLevelObjects.FlamerStarts().ToArray());

        var demo = Loaded(new Random(1));
        var at = demo.Flamers.Select(f => (f.WorldX, f.WorldY)).ToArray();
        // screenPlatformer.cs:296-299 adds (300,300) before LoadLevelObjects (:321).
        Assert.Equal(new[] { (300f, 300f), (400f, 400f), (500f, 400f) }, at);
        Assert.Contains((400f, 400f), at);
        Assert.Contains((500f, 400f), at);
        Assert.All(demo.Flamers, f =>
        {
            Assert.Equal(PhonoJackFlamerState.Stationary, f.State); // FlamerPlatformer.cs:189
            Assert.False(f.FacingLeft);                             // :188
        });
    }

    [Fact]
    public void EmbeddedObjectsXmlIsTheLegacyFileVerbatim()
    {
        var path = Path.Combine(HostBoundaryTests.RepoRoot(), LegacyObjects);
        Assert.True(File.Exists(path), path);

        static string[] Lines(string text) => text.Replace("\r\n", "\n").Split('\n')
            .Select(l => l.TrimEnd()).Reverse().SkipWhile(l => l.Length == 0).Reverse().ToArray();

        Assert.Equal(Lines(File.ReadAllText(path)), Lines(PhonoJackLevelObjects.SimpleLevelObjectsXml));
    }

    [Fact]
    public void FlamerConstantsAreFlamerXml()
    {
        Assert.Equal(3, PhonoJackFlamer.DrawOrder);                 // Flamer.xml:9
        Assert.Equal(0.15f, PhonoJackFlamer.TargetXSpeed);          // Flamer.xml:13
        Assert.Equal(0.0003f, PhonoJackFlamer.XAcceleration);
        Assert.Equal(0.0007f, PhonoJackFlamer.XDeceleration);
        Assert.Equal(100, PhonoJackFlamer.ChangeDirectionTime);     // Flamer.xml:14
        Assert.Equal(50, PhonoJackFlamer.MoveAfterShootingTimer);
        Assert.Equal(50, PhonoJackFlamer.ShootingTimer);
        Assert.Equal(40, PhonoJackFlamer.FramesBeforeShooting);     // Flamer.xml:17
        Assert.Equal(0, PhonoJackFlamer.ProjectileType);            // Flamer.xml:20
        Assert.Equal(10, PhonoJackFlamer.WalkingNumberFrames);      // Flamer.xml:23
        Assert.Equal(200, PhonoJackFlamer.WalkingMsBetweenFrames);
        Assert.False(PhonoJackFlamer.WalkingReversible);
        Assert.Equal(3, PhonoJackFlamer.ShootingNumberFrames);      // Flamer.xml:24
        Assert.Equal(400, PhonoJackFlamer.ShootingMsBetweenFrames);
        Assert.True(PhonoJackFlamer.ShootingReversible);
        Assert.Equal(75, PhonoJackFlamer.FrameWidth);
        Assert.Equal(115, PhonoJackFlamer.FrameHeight);
        Assert.Equal(150, PhonoJackFlamer.DrawBuffer);              // Flamer.xml:26
        Assert.Equal(500, PhonoJackFlamer.UpdateBuffer);
        Assert.Equal(75, PhonoJackFlamer.CollisionWidth);           // Flamer.xml:30
        Assert.Equal(115, PhonoJackFlamer.CharacterHeight);
        Assert.Equal(0.2f, PhonoJackFlamer.LengthOfFeetCheckScale); // Flamer.xml:31
        Assert.Equal(15, PhonoJackFlamer.LengthOfFeetCheck);        // (int)(0.2f * 75), FlamerPlatformer.cs:175
        Assert.Equal(37, PhonoJackFlamer.OriginX);                  // FlamerPlatformer.cs:184
        Assert.Equal(57, PhonoJackFlamer.OriginY);
    }

    [Fact]
    public void WithEveryRollPassingTheFireballLeaves40UpdatesAfterShootingStarts()
    {
        var random = new FixedRandom(_ => 0);
        var f = new PhonoJackFlamer(Floor, WorldW, WorldH, 600f, StandY);
        var shots = new List<PhonoJackProjectile>();

        int n = 0;
        while (f.State != PhonoJackFlamerState.Shooting)
        {
            f.Update(Dt, 0, 0, random, shots);
            Assert.True(++n < 1000, "never started shooting");
        }
        Assert.Empty(shots);
        Assert.False(f.FacingLeft); // Next(2) answered 0: RIGHT (FlamerPlatformer.cs:424)
        Assert.Equal(0f, f.XSpeed);

        // The next update starts the count at 1 and adds 1 (count 2); it fires when the count passes 40.
        for (int k = 1; k < 40; k++)
        {
            f.Update(Dt, 0, 0, random, shots);
            Assert.True(shots.Count == 0, $"fired early, {k} updates after Shooting started");
            Assert.Equal(PhonoJackFlamerState.Shooting, f.State);
        }
        float fx = f.WorldX, fy = f.WorldY;
        f.Update(Dt, 0, 0, random, shots);
        var p = Assert.Single(shots);
        Assert.Equal(1, f.ShotsFired);

        // Spawned at the Flamer's centre plus (25, 20), facing right (ProjectileLoader.cs:66, :76).
        Assert.Equal(fx + 25f, p.WorldX, 3);
        Assert.Equal(fy + 20f, p.WorldY, 3);
        Assert.Equal(0.08f, p.CurrentXSpeed);
    }

    [Fact]
    public void WithNoRollPassingThereAreNoFireballsIn600Updates()
    {
        var random = new FixedRandom(max => max - 1);
        var f = new PhonoJackFlamer(Floor, WorldW, WorldH, 600f, StandY);
        var shots = new List<PhonoJackProjectile>();
        for (int i = 0; i < 600; i++) f.Update(Dt, 0, 0, random, shots);
        Assert.Empty(shots);
        Assert.Equal(PhonoJackFlamerState.Stationary, f.State);
        Assert.True(random.Calls > 500, $"rolls {random.Calls}"); // it did roll, from the injected Random
    }

    [Fact]
    public void SeededDemoFiresWithinTenSecondsAndEachFlamerWaitsMoreThan40UpdatesBetweenShots()
    {
        var rig = new Rig(new Random(1));
        var fired = rig.Demo.Flamers.Select(_ => new List<int>()).ToArray();
        var last = rig.Demo.Flamers.Select(f => f.ShotsFired).ToArray();

        for (int step = 1; step <= 600; step++) // 10 s at 60 Hz
        {
            rig.Steps(1);
            for (int i = 0; i < fired.Length; i++)
            {
                int now = rig.Demo.Flamers[i].ShotsFired;
                Assert.True(now - last[i] <= 1, "two shots in one update");
                if (now > last[i]) fired[i].Add(step);
                last[i] = now;
            }
        }

        int total = fired.Sum(l => l.Count);
        Assert.True(total >= 1, "no Flamer fired in 600 updates");
        foreach (var steps in fired)
            for (int k = 1; k < steps.Count; k++)
                Assert.True(steps[k] - steps[k - 1] > PhonoJackFlamer.FramesBeforeShooting,
                    $"shots at {steps[k - 1]} and {steps[k]}");
    }

    [Fact]
    public void FlamersAreDrawnAfterTheLevelAndBeforeThePlayerWithOrigin37By57()
    {
        var rig = new Rig(new Random(1));
        rig.Steps(1);
        var rec = rig.Draw();
        var quads = rec.Commands.OfType<TrianglesCommand>().ToList();
        var names = quads.Select(c => c.Texture?.Name).ToList();

        var flamers = rig.Demo.Flamers.Where(f => f.OnScreen).ToList();
        Assert.NotEmpty(flamers);
        var flamerQuads = quads.Where(c => c.Texture?.Name.StartsWith(FlamerSprites, StringComparison.Ordinal) == true).ToList();
        Assert.Equal(flamers.Count, flamerQuads.Count);
        for (int i = 0; i < flamers.Count; i++)
        {
            var f = flamers[i];
            var q = flamerQuads[i];
            Assert.Equal(PhonoJackFlamer.AssetFor(f.Sheet), q.Texture!.Name);
            Assert.Equal(f.WorldX - rig.Demo.CameraLeft - 37, q.Vertices[0].Position.X, 3);
            Assert.Equal(f.WorldY - rig.Demo.CameraTop - 57, q.Vertices[0].Position.Y, 3);
            Assert.Equal(75f, q.Vertices[1].Position.X - q.Vertices[0].Position.X, 3);
            float w = q.Texture.Width;
            float u0 = f.Frame * 75 / w, u1 = (f.Frame + 1) * 75 / w;
            Assert.Equal(f.FacingLeft ? u1 : u0, q.Vertices[0].Uv.X, 5);
        }

        int tiles = names.LastIndexOf(Tiles);
        int firstFlamer = names.FindIndex(n => n != null && n.StartsWith(FlamerSprites, StringComparison.Ordinal));
        int player = names.FindIndex(n => n != null && n.StartsWith(PlayerSprites, StringComparison.Ordinal));
        Assert.True(tiles >= 0 && tiles < firstFlamer && firstFlamer < player, string.Join(",", names));
    }

    [Fact]
    public void FireballsAreDrawnWithOrigin27By12AndMirroredWhenHeadingLeft()
    {
        var rig = new Rig(new Random(1));
        PhonoJackProjectile? seen = null;
        var previous = new HashSet<PhonoJackProjectile>();
        for (int step = 0; step < 600 && seen == null; step++)
        {
            rig.Steps(1);
            // Live for at least two updates, so it has moved and set its heading (Projectile.cs:153-157).
            seen = rig.Demo.Projectiles.FirstOrDefault(p => previous.Contains(p) && p.OnScreen && p.Active && p.Rotation == 0f);
            previous = new HashSet<PhonoJackProjectile>(rig.Demo.Projectiles);
        }
        Assert.True(seen != null, "no fireball on screen in 600 updates");

        var rec = rig.Draw();
        var names = rec.Commands.OfType<TrianglesCommand>().Select(c => c.Texture?.Name).ToList();
        var fireballs = rec.Commands.OfType<TrianglesCommand>().Where(c => c.Texture?.Name == Fireball).ToList();
        var drawn = rig.Demo.Projectiles.Where(p => p.OnScreen).ToList();
        Assert.Equal(drawn.Count, fireballs.Count);

        int i = drawn.IndexOf(seen!);
        var q = fireballs[i];
        Assert.Equal(seen!.WorldX - rig.Demo.CameraLeft - 27, q.Vertices[0].Position.X, 3);
        Assert.Equal(seen.WorldY - rig.Demo.CameraTop - 12, q.Vertices[0].Position.Y, 3);
        float w = q.Texture!.Width;
        float u0 = seen.Frame * 55 / w, u1 = (seen.Frame + 1) * 55 / w;
        Assert.Equal(seen.FacingLeft ? u1 : u0, q.Vertices[0].Uv.X, 5);
        Assert.Equal(seen.CurrentXSpeed < 0f, seen.FacingLeft);

        // Fireballs share the Flamers' draw order: after the level, before the player.
        int fb = names.IndexOf(Fireball);
        int tiles = names.LastIndexOf(Tiles);
        int player = names.FindIndex(n => n != null && n.StartsWith(PlayerSprites, StringComparison.Ordinal));
        Assert.True(tiles < fb && fb < player, string.Join(",", names));
    }

    [Fact]
    public void NoRandomIsMadeInTheDemoFolder()
    {
        var dir = Path.Combine(HostBoundaryTests.RepoRoot(), "src", "XnaDemos", "Demos", "PhonoJack");
        var newRandom = new Regex(@"new\s+Random\b");
        foreach (var file in Directory.GetFiles(dir, "*.cs"))
            Assert.DoesNotMatch(newRandom, File.ReadAllText(file));
    }

    [Fact]
    public void NoCodeTestsAFireballAgainstThePlayer()
    {
        // Fireballs deal no damage, as in the original: the projectile and its draw/update never read the player.
        var dir = Path.Combine(HostBoundaryTests.RepoRoot(), "src", "XnaDemos", "Demos", "PhonoJack");
        var projectile = File.ReadAllText(Path.Combine(dir, "PhonoJackProjectile.cs"));
        Assert.DoesNotContain("PhonoJackPlayer", projectile);
        Assert.Contains("Fireballs deal no damage", projectile);
        Assert.Null(typeof(PhonoJackPlayer).GetMethods().FirstOrDefault(m => m.GetParameters().Any(p => p.ParameterType == typeof(PhonoJackProjectile))));
    }
}
