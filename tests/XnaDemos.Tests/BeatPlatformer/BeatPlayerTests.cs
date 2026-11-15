using XnaDemos.Demos.BeatPlatformer;

namespace XnaDemos.Tests.BeatPlatformer;

public class BeatPlayerTests
{
    /// <summary>The fixed 60 Hz step in ms that the demo passes (dt * 1000).</summary>
    private const float FrameMs = 1000f / 60f;

    private const int FloorTop = 1000;
    private const int FloorBottom = 1199;
    /// <summary>Last empty row above the floor: where a player standing on it rests.</summary>
    private const int StandY = FloorTop - 1;

    /// <summary>The real level's size, empty except a solid floor at rows 1000..1199.</summary>
    private static LevelMask FloorMask()
    {
        const int w = 5120, h = 1440;
        var solid = new bool[w * h];
        for (int y = FloorTop; y <= FloorBottom; y++)
            for (int x = 0; x < w; x++)
                solid[y * w + x] = true;
        return new LevelMask(w, h, solid);
    }

    private static void Idle(BeatPlayer p, LevelMask mask, int steps)
    {
        for (int i = 0; i < steps; i++) p.Step(FrameMs, false, false, false, 0f, mask);
    }

    private static BeatPlayer Settled(LevelMask mask)
    {
        var p = new BeatPlayer(150, 200);
        Idle(p, mask, 180);
        Assert.Equal(StandY, p.Y);
        Assert.True(p.Grounded);
        return p;
    }

    [Fact]
    public void SpawnAboveGroundLandsOnLastEmptyRowAboveFloor()
    {
        var mask = FloorMask();
        var p = new BeatPlayer(150, 200);
        Idle(p, mask, 180);
        Assert.Equal(999f, p.Y);
        Assert.Equal(150f, p.X);
        Assert.Equal(0f, p.YSpeed);
        Assert.True(p.Grounded);

        Idle(p, mask, 30);
        Assert.Equal(999f, p.Y);
    }

    [Fact]
    public void StandingStillKeepsTheSameYForTwoSeconds()
    {
        var mask = FloorMask();
        var p = Settled(mask);
        float y0 = p.Y;
        for (int i = 0; i < 120; i++)
        {
            p.Step(FrameMs, false, false, false, 0f, mask);
            Assert.Equal(y0, p.Y);
        }
        Assert.Equal(999f, p.Y);
        Assert.Equal(150f, p.X);
        Assert.False(p.Walking);
    }

    [Fact]
    public void HoldingRightForOneSecondAtTopSpeedMovesWalkSpeedTimes1000()
    {
        var mask = FloorMask();
        var p = Settled(mask);

        // Reach top speed first.
        for (int i = 0; i < 120; i++) p.Step(FrameMs, true, false, false, 0f, mask);
        Assert.Equal(BeatPlayer.MaxXSpeed, p.XSpeed);

        // The original adds the key accel, then decelerates (the stick is centred, Player.cs:111),
        // moves, and only then caps (Player.cs:244-251). So each step at top speed moves with
        // maxxspeed + 0.1 - xdeceleration * frameMs = 1.0583 px/ms.
        float speed = BeatPlayer.MaxXSpeed + BeatPlayer.KeyAccel - BeatPlayer.XDeceleration * FrameMs;
        Assert.Equal(1.0f, BeatPlayer.MaxXSpeed);
        Assert.Equal(0.1f, BeatPlayer.KeyAccel);
        Assert.Equal(0.0025f, BeatPlayer.XDeceleration);

        float x0 = p.X;
        for (int i = 0; i < 60; i++) p.Step(FrameMs, true, false, false, 0f, mask);
        float dx = p.X - x0;

        float expected = speed * 1000f;
        float oneStep = speed * FrameMs;
        Assert.True(Math.Abs(dx - expected) <= oneStep, $"dx {dx}, expected {expected} +/- {oneStep}");
        Assert.Equal(999f, p.Y);
        Assert.True(p.Walking);
        Assert.False(p.FacingLeft);
    }

    [Fact]
    public void JumpApexMatchesTheOriginalConstants()
    {
        var mask = FloorMask();
        var p = Settled(mask);

        // Each step: gravity is added to y speed, then y moves by speed * frameMs (Player.cs:129-137).
        // Rise while the speed is still negative.
        Assert.Equal(2.5f, BeatPlayer.JumpImpulse);
        Assert.Equal(0.008f, BeatPlayer.Gravity);
        float v = -BeatPlayer.JumpImpulse;
        double expectedRise = 0;
        while (true)
        {
            v += BeatPlayer.Gravity * FrameMs;
            if (v >= 0f) break;
            expectedRise += -v * FrameMs;
        }

        p.Step(FrameMs, false, false, true, 0f, mask);
        float minY = p.Y;
        for (int i = 0; i < 120; i++)
        {
            p.Step(FrameMs, false, false, false, 0f, mask);
            minY = Math.Min(minY, p.Y);
        }

        double rise = StandY - minY;
        Assert.True(Math.Abs(rise - expectedRise) <= 1.0, $"rise {rise}, expected {expectedRise}");
        Assert.InRange(expectedRise, 300, 450); // about 370 px: a sanity check on the loop itself
        // And he comes back down onto the floor.
        Assert.Equal(999f, p.Y);
        Assert.True(p.Grounded);
    }

    [Fact]
    public void JumpOnlyFromTheGround()
    {
        var mask = FloorMask();
        var p = new BeatPlayer(150, 200);
        p.Step(FrameMs, false, false, true, 0f, mask);
        Assert.True(p.YSpeed > 0f, "in the air a jump press does nothing; gravity only");
    }

    [Fact]
    public void RightWinsOverLeftAndLeftFacesLeft()
    {
        var mask = FloorMask();
        var p = Settled(mask);
        p.Step(FrameMs, true, true, false, 0f, mask);
        Assert.True(p.XSpeed > 0f);
        Assert.False(p.FacingLeft);

        var q = Settled(mask);
        q.Step(FrameMs, false, true, false, 0f, mask);
        Assert.True(q.XSpeed < 0f);
        Assert.True(q.FacingLeft);
    }

    [Fact]
    public void StickAcceleratesAndTurns()
    {
        var mask = FloorMask();
        var p = Settled(mask);
        p.Step(FrameMs, false, false, false, -0.5f, mask);
        // No deceleration while the stick is off centre (Player.cs:111).
        Assert.Equal(-0.5f * BeatPlayer.StickAccel, p.XSpeed, 6);
        Assert.True(p.FacingLeft);
    }

    [Fact]
    public void StepUpLoopAtTheTopEdgeIsAWallNotACrash()
    {
        // 100x100: solid from x=60 rightwards on every row, so there is nothing to step onto.
        const int w = 100, h = 100;
        var solid = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 60; x < w; x++)
                solid[y * w + x] = true;
        var mask = new LevelMask(w, h, solid);

        var p = new BeatPlayer(40, 0.5f);
        p.Step(FrameMs, true, false, false, 0f, mask);
        Assert.Equal(40f, p.X);
        Assert.True(p.XSpeed < 0f, "bounced off the wall");
    }

    [Fact]
    public void FloorWalkBackWithNoClearPixelAboveStaysPut()
    {
        // Column x=10 solid top to bottom; the player is inside it.
        const int w = 20, h = 20;
        var solid = new bool[w * h];
        for (int y = 0; y < h; y++) solid[y * w + 10] = true;
        var mask = new LevelMask(w, h, solid);

        var p = new BeatPlayer(10, 5);
        p.Step(FrameMs, false, false, false, 0f, mask);
        Assert.Equal(5f, p.Y);
        Assert.Equal(0f, p.YSpeed);
    }
}
