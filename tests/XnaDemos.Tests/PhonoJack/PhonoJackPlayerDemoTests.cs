using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.PhonoJack;
using XnaDemos.Framework;

namespace XnaDemos.Tests.PhonoJack;

/// <summary>The player inside the demo: controls, camera follow, the F1 cross-hair and the sprite.</summary>
public class PhonoJackPlayerDemoTests
{
    private static readonly Size Virtual = new(1280, 720);
    private const float Dt = 1f / 60f;
    private const string Cursor = "PhonoJack/fx/target";
    private const string PlayerSprites = "PhonoJack/sprites/phonojack/";

    private sealed class Rig
    {
        public PhonoJackDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1280, 720, 1280, 720);

        public Rig()
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(1), Virtual));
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

        public InputFrame Frame() => _tracker.Step(Source, _box, Virtual);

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

    private static TrianglesCommand[] Quads(DrawRecorder rec, string texture) =>
        rec.Commands.OfType<TrianglesCommand>().Where(c => c.Texture?.Name == texture).ToArray();

    private static TrianglesCommand[] PlayerQuads(DrawRecorder rec) =>
        rec.Commands.OfType<TrianglesCommand>()
            .Where(c => c.Texture?.Name.StartsWith(PlayerSprites, StringComparison.Ordinal) == true).ToArray();

    [Fact]
    public void PlayerStartsAtTheLevelStartWithTheCrossHairOff()
    {
        var rig = new Rig();
        Assert.Equal(400f, rig.Demo.Player.WorldX);
        Assert.Equal(400f, rig.Demo.Player.WorldY);
        Assert.False(rig.Demo.DebugCursor);
        var rec = rig.Draw();
        Assert.Empty(Quads(rec, Cursor));
        var q = Assert.Single(PlayerQuads(rec));
        Assert.Equal(PhonoJackPlayer.AssetFor(PhonoJackSheet.Stand), q.Texture!.Name);
    }

    [Theory]
    [InlineData(Key.Right, false)]
    [InlineData(Key.D, false)]
    [InlineData(Key.Left, true)]
    [InlineData(Key.A, true)]
    public void ArrowsAndADRunThePlayer(Key key, bool left)
    {
        var rig = new Rig();
        rig.Source.Keys.Add(key);
        rig.Steps(1);
        var p = rig.Demo.Player;
        Assert.True(left ? p.XSpeed < 0f : p.XSpeed > 0f, $"xspeed {p.XSpeed}");
        Assert.Equal(left, p.FacingLeft);
    }

    [Theory]
    [InlineData(PadButton.DPadRight, false)]
    [InlineData(PadButton.DPadLeft, true)]
    public void DPadRunsThePlayer(PadButton button, bool left)
    {
        var rig = new Rig();
        rig.Source.PadButtons.Add(button);
        rig.Steps(1);
        var p = rig.Demo.Player;
        Assert.True(left ? p.XSpeed < 0f : p.XSpeed > 0f, $"xspeed {p.XSpeed}");
        Assert.Equal(left, p.FacingLeft);
    }

    [Theory]
    [InlineData(1f, false)]
    [InlineData(-1f, true)]
    public void LeftStickRunsThePlayer(float x, bool left)
    {
        var rig = new Rig();
        rig.Source.LeftStick = new Vector2(x, 0f);
        rig.Steps(1);
        var p = rig.Demo.Player;
        Assert.True(left ? p.XSpeed < 0f : p.XSpeed > 0f, $"xspeed {p.XSpeed}");
        Assert.Equal(left, p.FacingLeft);
    }

    [Fact]
    public void NoInputDoesNotJump()
    {
        var rig = new Rig();
        rig.Steps(1);
        Assert.True(rig.Demo.Player.YSpeed >= 0f);
        Assert.NotEqual(PhonoJackPlayerState.Jumping, rig.Demo.Player.State);
    }

    [Theory]
    [InlineData(Key.Space)]
    [InlineData(Key.Z)]
    [InlineData(Key.Up)]
    public void JumpKeysJump(Key key)
    {
        // Not yet confirmed airborne at the first update, so the jump is allowed (PhonoJackPlatformer.cs:753).
        var rig = new Rig();
        rig.Source.Keys.Add(key);
        rig.Steps(1);
        Assert.True(rig.Demo.Player.YSpeed < -1f, $"yspeed {rig.Demo.Player.YSpeed}");
        Assert.Equal(PhonoJackPlayerState.Jumping, rig.Demo.Player.State);
    }

    [Theory]
    [InlineData(PadButton.A)]
    [InlineData(PadButton.B)]
    public void PadJumpButtonsJump(PadButton button)
    {
        var rig = new Rig();
        rig.Source.PadButtons.Add(button);
        rig.Steps(1);
        Assert.True(rig.Demo.Player.YSpeed < -1f, $"yspeed {rig.Demo.Player.YSpeed}");
        Assert.Equal(PhonoJackPlayerState.Jumping, rig.Demo.Player.State);
    }

    [Theory]
    [InlineData(Key.LeftShift)]
    [InlineData(Key.X)]
    public void FastKeysMapToFastAccelerationAndDoNotJump(Key key)
    {
        var rig = new Rig();
        rig.Source.Keys.Add(key);
        var input = PhonoJackPlayerInput.From(rig.Frame());
        Assert.True(input.FastDown && input.FastPressed);
        Assert.False(input.JumpDown || input.JumpPressed);
    }

    [Fact]
    public void PadXMapsToFastAccelerationAndDoesNotJump()
    {
        var rig = new Rig();
        rig.Source.PadButtons.Add(PadButton.X);
        var input = PhonoJackPlayerInput.From(rig.Frame());
        Assert.True(input.FastDown && input.FastPressed);
        Assert.False(input.JumpDown || input.JumpPressed);
    }

    [Fact]
    public void InputMappingHeldPressedAndReleased()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.Space);
        rig.Source.Keys.Add(Key.LeftShift);
        var down = PhonoJackPlayerInput.From(rig.Frame());
        Assert.True(down.JumpDown && down.JumpPressed && !down.JumpReleased);
        Assert.True(down.FastDown && down.FastPressed && !down.FastReleased);

        rig.Source.Keys.Add(Key.Z);
        var held = PhonoJackPlayerInput.From(rig.Frame());
        Assert.True(held.JumpDown && !held.JumpReleased);

        // Space up but Z still down: not released.
        rig.Source.Keys.Remove(Key.Space);
        var partly = PhonoJackPlayerInput.From(rig.Frame());
        Assert.True(partly.JumpDown && !partly.JumpReleased);

        rig.Source.Keys.Remove(Key.Z);
        rig.Source.Keys.Remove(Key.LeftShift);
        var up = PhonoJackPlayerInput.From(rig.Frame());
        Assert.True(!up.JumpDown && up.JumpReleased);
        Assert.True(!up.FastDown && up.FastReleased);

        var none = PhonoJackPlayerInput.From(rig.Frame());
        Assert.Equal(default(PhonoJackPlayerInput), none);
    }

    [Fact]
    public void CameraFollowsThePlayerWithTheEdgeClamp()
    {
        var rig = new Rig();
        for (int i = 0; i < 30; i++)
        {
            rig.Steps(1);
            AssertCameraOnPlayer(rig.Demo);
        }
        // x 400 is within half a screen of the left edge: clamped.
        Assert.Equal(0, rig.Demo.CameraLeft);

        // Near the right edge: clamped to the world width minus a screen.
        rig.Demo.Player.SetPosition(4300f, 1300f);
        rig.Steps(1);
        AssertCameraOnPlayer(rig.Demo);
        Assert.Equal(4352 - 1280, rig.Demo.CameraLeft);

        // Mid-world: centred on the player.
        rig.Demo.Player.SetPosition(2000f, 700f);
        rig.Steps(1);
        AssertCameraOnPlayer(rig.Demo);
        Assert.Equal((int)(rig.Demo.Player.WorldX - 640), rig.Demo.CameraLeft);
    }

    private static void AssertCameraOnPlayer(PhonoJackDemo demo)
    {
        var p = demo.Player;
        float cx = Math.Clamp(p.WorldX, 640f, 4352f - 640f);
        float cy = Math.Clamp(p.WorldY, 360f, 1536f - 360f);
        Assert.Equal((int)(cx - 640), demo.CameraLeft);
        Assert.Equal((int)(cy - 360), demo.CameraTop);
    }

    [Fact]
    public void F1TogglesTheDebugCursor()
    {
        var rig = new Rig();
        rig.Tap(Key.F1);
        Assert.True(rig.Demo.DebugCursor);
        // The cross-hair starts on the player.
        Assert.Equal(Math.Clamp(rig.Demo.Player.WorldX, 0f, 4351f), rig.Demo.CursorX, 0);

        float x0 = rig.Demo.CursorX;
        rig.Source.Keys.Add(Key.Right);
        rig.Steps(10);
        Assert.Equal(x0 + 50f, rig.Demo.CursorX, 3);
        Assert.Equal(0f, rig.Demo.Player.XSpeed); // the player gets no input meanwhile
        Assert.Equal((int)(Math.Clamp(rig.Demo.CursorX, 640f, 4352f - 640f) - 640), rig.Demo.CameraLeft);
        Assert.Single(Quads(rig.Draw(), Cursor));
        Assert.Single(PlayerQuads(rig.Draw()));
        rig.Source.Keys.Remove(Key.Right);

        rig.Tap(Key.F1);
        Assert.False(rig.Demo.DebugCursor);
        Assert.Empty(Quads(rig.Draw(), Cursor));

        float cursorX = rig.Demo.CursorX;
        rig.Source.Keys.Add(Key.Right);
        rig.Steps(1);
        Assert.Equal(cursorX, rig.Demo.CursorX);
        Assert.True(rig.Demo.Player.XSpeed > 0f);
    }

    [Fact]
    public void PlayerSpriteIsTheSheetFrameAtItsScreenPoint()
    {
        var rig = new Rig();
        rig.Source.Keys.Add(Key.Left);
        rig.Steps(12);
        var p = rig.Demo.Player;
        var q = Assert.Single(PlayerQuads(rig.Draw()));
        Assert.Equal(PhonoJackPlayer.AssetFor(p.Sheet), q.Texture!.Name);

        // Origin (105 / 2, 135 / 2) = (52, 67) by int division (PhonoJackPlatformer.cs:262).
        Assert.Equal(p.WorldX - rig.Demo.CameraLeft - 52, q.Vertices[0].Position.X, 3);
        Assert.Equal(p.WorldY - rig.Demo.CameraTop - 67, q.Vertices[0].Position.Y, 3);
        Assert.Equal(105f, q.Vertices[1].Position.X - q.Vertices[0].Position.X, 3);
        Assert.Equal(135f, q.Vertices[3].Position.Y - q.Vertices[0].Position.Y, 3);

        // Source frame Frame * 105, u swapped when flipped.
        float w = q.Texture!.Width;
        float u0 = p.Frame * 105 / w, u1 = (p.Frame + 1) * 105 / w;
        Assert.Equal(p.Flip ? u1 : u0, q.Vertices[0].Uv.X, 5);
        Assert.Equal(p.Flip ? u0 : u1, q.Vertices[1].Uv.X, 5);
    }

    [Fact]
    public void PlayerSourceFilesAreInTheDemoFolderCoveredByTheAsciiCheck()
    {
        // DemoSourceIsAsciiWithNoHostLibraryNames reads every *.cs in this folder.
        var dir = Path.Combine(HostBoundaryTests.RepoRoot(), "src", "XnaDemos", "Demos", "PhonoJack");
        var files = Directory.GetFiles(dir, "*.cs").Select(f => Path.GetFileName(f)).ToArray();
        Assert.Contains("PhonoJackPlayer.cs", files);
        Assert.Contains("PhonoJackPlayerInput.cs", files);
    }
}
