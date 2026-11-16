using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.GoodOleGolf;
using XnaDemos.Framework;

namespace XnaDemos.Tests.GoodOleGolf;

public class GolfKeyboardTests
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

        public void Tap(Key key)
        {
            Source.Keys.Add(key);
            Steps(1);
            Source.Keys.Remove(key);
            Steps(1);
        }

        public int UntexturedDraws()
        {
            var rec = new DrawRecorder();
            Demo.Draw(rec);
            return rec.Commands.OfType<TrianglesCommand>().Count(c => c.Texture == null);
        }

        public void RunSwingOut()
        {
            int guard = 0;
            while (Demo.GameState == GolfGameState.NormalSwing && guard++ < 200) Steps(1);
        }
    }

    // ---- Pure logic ----

    [Fact]
    public void AimTurnsAtNinetyDegreesPerSecond()
    {
        Assert.Equal(90f, GolfKeyboard.AimRateDegPerSec);
        Assert.Equal(45f, GolfKeyboard.AimStartDeg);
        Assert.Equal(54f, GolfKeyboard.StepAim(45f, +1, 0.1f), 0.0001f);
        Assert.Equal(36f, GolfKeyboard.StepAim(45f, -1, 0.1f), 0.0001f);
        Assert.Equal(45f, GolfKeyboard.StepAim(45f, 0, 0.1f));
        // One second of 60 Hz steps is 90 degrees.
        float a = 0f;
        for (int i = 0; i < 60; i++) a = GolfKeyboard.StepAim(a, +1, Dt);
        Assert.Equal(90f, a, 0.001f);
    }

    [Fact]
    public void AimIsClampedBetweenFlatAndStraightUp()
    {
        Assert.Equal(90f, GolfKeyboard.StepAim(85f, +1, 1f));
        Assert.Equal(0f, GolfKeyboard.StepAim(5f, -1, 1f));
        Assert.Equal(GolfKeyboard.AimMinDeg, GolfKeyboard.StepAim(0f, -1, Dt));
        Assert.Equal(GolfKeyboard.AimMaxDeg, GolfKeyboard.StepAim(90f, +1, Dt));
    }

    [Fact]
    public void FortyFiveDegreePointerIsAnUpForwardDrag()
    {
        var press = new Vector2(400, 240);
        var p = GolfKeyboard.AimPointer(press, 45f);
        var drag = p - press;
        Assert.Equal(100f, drag.Length(), 0.001f);
        Assert.True(drag.X > 0);   // forward: the hole is to the right of the tee
        Assert.True(drag.Y < 0);   // up: screen Y is down
        Assert.Equal(drag.X, -drag.Y, 0.001f);

        // NormalSwing given that drag launches up and forward, the same as the mouse drag.
        var kb = new NormalSwing();
        kb.Update(16f, true, true, press);
        for (int i = 0; i < 30; i++) kb.Update(16f, false, true, p);
        var mouse = new NormalSwing();
        mouse.Update(16f, true, true, press);
        for (int i = 0; i < 30; i++) mouse.Update(16f, false, true, press + new Vector2(70.71068f, -70.71068f));
        for (int i = 0; i < 100 && !kb.HasInitialSwingFinished; i++) { kb.Update(16f, false, false, p); mouse.Update(16f, false, false, p); }
        Assert.True(kb.HasInitialSwingFinished);
        Assert.True(kb.BallLaunchVelocity.X > 0 && kb.BallLaunchVelocity.Y < 0);
        Assert.Equal(mouse.BallLaunchVelocity.X, kb.BallLaunchVelocity.X, 0.001f);
        Assert.Equal(mouse.BallLaunchVelocity.Y, kb.BallLaunchVelocity.Y, 0.001f);
    }

    [Fact]
    public void PanMovesSixHundredPixelsPerSecondAndClamps()
    {
        Assert.Equal(600f, GolfKeyboard.PanSpeed);
        var f = GolfKeyboard.Pan(new Vector2(800, 431), +1, 0.5f, 1600, 480);
        Assert.Equal(new Vector2(1100, 431), f);
        f = GolfKeyboard.Pan(new Vector2(800, 431), -1, 0.5f, 1600, 480);
        Assert.Equal(new Vector2(500, 431), f);
        Assert.Equal(1599f, GolfKeyboard.Pan(new Vector2(1590, 431), +1, 1f, 1600, 480).X);
        Assert.Equal(0f, GolfKeyboard.Pan(new Vector2(10, 431), -1, 1f, 1600, 480).X);
        Assert.Equal(479f, GolfKeyboard.Pan(new Vector2(10, 500), +1, Dt, 1600, 480).Y);
    }

    // ---- In the demo ----

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    public void MenuStartsTheGameFromTheKeyboard(Key key)
    {
        var rig = new Rig();
        rig.Steps(320);   // splash times out
        Assert.Equal(GolfProgramState.Menu, rig.Demo.ProgramState);
        rig.Tap(key);
        Assert.Equal(GolfProgramState.Game, rig.Demo.ProgramState);
        Assert.Equal(GolfGameState.ViewingLevel, rig.Demo.GameState);
        Assert.Equal(0, rig.Demo.CurrentLevel);
        Assert.NotNull(rig.Demo.Ball);
    }

    [Theory]
    [InlineData(Key.Right, +1)]
    [InlineData(Key.D, +1)]
    [InlineData(Key.Left, -1)]
    [InlineData(Key.A, -1)]
    public void ArrowsAndADPanWhileViewing(Key key, int sign)
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        rig.Source.Keys.Add(Key.Right);
        rig.Steps(60);   // move off the tee so a left pan has room
        rig.Source.Keys.Remove(Key.Right);
        var f0 = rig.Demo.ViewFocus;
        rig.Source.Keys.Add(key);
        rig.Steps(30);
        rig.Source.Keys.Remove(key);
        Assert.Equal(GolfGameState.ViewingLevel, rig.Demo.GameState);
        Assert.Equal(f0.X + sign * 300f, rig.Demo.ViewFocus.X, 0.01f);
        Assert.Equal(f0.Y, rig.Demo.ViewFocus.Y);
    }

    [Fact]
    public void EnterTeesOff()
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        rig.Tap(Key.Enter);
        Assert.Equal(GolfGameState.NormalSwing, rig.Demo.GameState);
    }

    [Fact]
    public void SpaceHeldAimsAndReleasingSwingsUpAndForward()
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        rig.Tap(Key.Space);   // tee off
        Assert.Equal(GolfGameState.NormalSwing, rig.Demo.GameState);
        Assert.Null(rig.Demo.Swing.PowerBarFraction);
        int linesBefore = rig.UntexturedDraws();

        rig.Source.Keys.Add(Key.Space);
        rig.Steps(1);
        Assert.Equal(SwingState.Pressing, rig.Demo.Swing.State);
        Assert.Equal(GolfSwingOwner.Keyboard, rig.Demo.SwingOwner);
        Assert.Equal(45f, rig.Demo.KeyboardAimDeg);
        rig.Steps(20);
        Assert.True(rig.Demo.Swing.TimeHeld > 0);
        Assert.Equal(linesBefore + 1, rig.UntexturedDraws());   // the aim line

        rig.Source.Keys.Add(Key.W);
        rig.Steps(10);
        rig.Source.Keys.Remove(Key.W);
        Assert.Equal(60f, rig.Demo.KeyboardAimDeg, 0.01f);
        rig.Source.Keys.Add(Key.Down);
        rig.Steps(20);
        rig.Source.Keys.Remove(Key.Down);
        Assert.Equal(30f, rig.Demo.KeyboardAimDeg, 0.01f);

        rig.Source.Keys.Remove(Key.Space);
        rig.RunSwingOut();
        Assert.Equal(GolfGameState.BallInMotion, rig.Demo.GameState);
        Assert.Equal(1, rig.Demo.Levels[0].NumberOfShots);
        var v = rig.Demo.Swing.BallLaunchVelocity;
        Assert.True(v.X > 0 && v.Y < 0);
        Assert.Equal(30.0, Math.Atan2(-v.Y, v.X) * 180.0 / Math.PI, 0.01);
    }

    [Fact]
    public void MouseSwingDrawsNoAimLine()
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        rig.Tap(Key.Space);
        int linesBefore = rig.UntexturedDraws();
        rig.Source.MousePosition = new Vector2(400, 300);
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(10);
        Assert.Equal(GolfSwingOwner.Mouse, rig.Demo.SwingOwner);
        Assert.Equal(linesBefore, rig.UntexturedDraws());
    }

    [Fact]
    public void TheInputThatStartedTheSwingOwnsIt()
    {
        // Keyboard first: the mouse going down and up does not end it.
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        rig.Tap(Key.Space);
        rig.Source.Keys.Add(Key.Space);
        rig.Steps(5);
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(5);
        rig.Source.MouseButtons.Remove(MouseButton.Left);
        rig.Steps(5);
        Assert.Equal(SwingState.Pressing, rig.Demo.Swing.State);
        Assert.Equal(GolfSwingOwner.Keyboard, rig.Demo.SwingOwner);
        rig.Source.Keys.Remove(Key.Space);
        rig.Steps(1);
        Assert.NotEqual(SwingState.Pressing, rig.Demo.Swing.State);

        // Mouse first: Space going down and up does not end it.
        var rig2 = new Rig();
        rig2.Demo.StartLevel(0);
        rig2.Tap(Key.Space);
        rig2.Source.MousePosition = new Vector2(400, 300);
        rig2.Source.MouseButtons.Add(MouseButton.Left);
        rig2.Steps(5);
        rig2.Source.Keys.Add(Key.Space);
        rig2.Steps(5);
        rig2.Source.Keys.Remove(Key.Space);
        rig2.Steps(5);
        Assert.Equal(SwingState.Pressing, rig2.Demo.Swing.State);
        Assert.Equal(GolfSwingOwner.Mouse, rig2.Demo.SwingOwner);
        rig2.Source.MouseButtons.Remove(MouseButton.Left);
        rig2.Steps(1);
        Assert.NotEqual(SwingState.Pressing, rig2.Demo.Swing.State);
    }

    [Fact]
    public void SpaceContinuesAfterAHoleAndAtTheEnd()
    {
        var rig = new Rig();
        rig.Demo.StartLevel(0);
        for (int hole = 0; hole < 4; hole++)
        {
            rig.Demo.ForceHoleComplete(1);
            rig.Tap(Key.Space);
            Assert.Equal(GolfGameState.ViewingLevel, rig.Demo.GameState);
        }
        Assert.Equal(GolfProgramState.EndGame, rig.Demo.ProgramState);
        rig.Tap(Key.Space);
        Assert.Equal(GolfProgramState.SplashScreen, rig.Demo.ProgramState);
    }
}
