using XnaDemos.Demos.PhonoJack;

namespace XnaDemos.Tests.PhonoJack;

/// <summary>
/// PhonoJackPlayer driven directly at 60 Hz against synthetic collision maps. Expected values are
/// worked out here from the original constants, written out again below (not read from the player).
/// </summary>
public class PhonoJackPlayerTests
{
    private const float Dt = 1f / 60f;
    /// <summary>The update's float ms, as the player takes it (BasePlatformerCharacter.cs:169-171): 16.67.</summary>
    private static readonly float Ft = Math.Min(Dt * 1000f, 50f);

    // The original's numbers, typed in again from the sources.
    private const float Low = 0.00022f, High = 0.0010f, OriginalAir = 0.0005f, Decel = 0.0018f, MaxX = 1.0f; // PhonoJack.xml:13
    private const float RunBreakout = 0.6f;                                                                  // PhonoJack.xml:14
    private const float OriginalJumpInstant = 1.2f, JumpAcc = 0.002f, WallJumpX = 0.4f;                      // PhonoJack.xml:15
    // Operator tuning (2026-11-28), deliberate departures: air acceleration x3, jump impulse x1.5.
    // The behaviour tests below work from these.
    private const float Air = 0.0015f, JumpInstant = 1.8f;
    private const int MaxJumpAccTime = 250;                                                          // PhonoJack.xml:15
    private const int ConfirmJump = 10, ConfirmJumpAnimation = 20;                                   // PhonoJack.xml:23
    private const int Height = 135, Width = 105;                                                     // PhonoJack.xml:27
    private const float G = 0.0035f;                                                                 // BasePlatformerCharacter.cs:49
    private const int FloorCorrection = 6;                                                           // BasePlatformerCharacter.cs:102

    // Synthetic world.
    private const int WorldW = 20000, WorldH = 2000;
    private const float FloorY = 1000f;
    private const uint Clear = 0x00FFFFFF, Solid = 0xFF000000, Sticky = 0xFF00FF00, OffGrid = 1;

    private static bool Outside(float x, float y) => x < 0 || y < 0 || x >= WorldW || y >= WorldH;

    /// <summary>Solid for y >= 1000, clear above, 1 outside the world.</summary>
    private static uint Floor(float x, float y) => Outside(x, y) ? OffGrid : y >= FloorY ? Solid : Clear;

    /// <summary>A sticky column for x >= 600 (right wall) above a far floor.</summary>
    private static uint RightWall(float x, float y) => Outside(x, y) ? OffGrid : x >= 600f ? Sticky : y >= 1900f ? Solid : Clear;

    /// <summary>A sticky column for x &lt; 400 (left wall) above a far floor.</summary>
    private static uint LeftWall(float x, float y) => Outside(x, y) ? OffGrid : x < 400f ? Sticky : y >= 1900f ? Solid : Clear;

    /// <summary>
    /// y with the feet probe row (centre + 67 - 6, BasePlatformerCharacter.cs:297) on the last clear
    /// row above the floor: where the floor walk-back leaves a standing player.
    /// </summary>
    private static readonly float StandY = FloorY - 1f - ((Height / 2) - FloorCorrection);

    private static PhonoJackPlayer OnFloor(float x = 200f) => new(Floor, WorldW, WorldH, x, StandY);

    private static readonly PhonoJackPlayerInput None = default;
    private static readonly PhonoJackPlayerInput RightHeld = new() { Right = true };
    private static readonly PhonoJackPlayerInput LeftHeld = new() { Left = true };

    /// <summary>
    /// Idles until the player stands with a contact step behind it and another one next (the feet
    /// row at least 0.05 px into the last clear row, more than the 0.028 px the 16.67 ms gravity
    /// step falls short of 1 px), so a jump pressed next starts from the ground with yspeed 0.
    /// </summary>
    private static void SettleForPress(PhonoJackPlayer p)
    {
        for (int i = 0; i < 200; i++)
        {
            p.Update(Dt, None);
            if (p.Grounded && p.YSpeed == 0f && p.WorldY + ((Height / 2) - FloorCorrection) - (FloorY - 1f) >= 0.05f) return;
        }
        Assert.Fail("player never settled");
    }

    /// <summary>
    /// The flat floor as the original runs it (BasePlatformerCharacter.cs:282-343), y only: gravity,
    /// move, then walk the feet row back up 1 px at a time out of the floor; a first pass that is
    /// already clear means airborne this update. Same float operations, in the same order, as the port.
    /// </summary>
    private sealed class FloorReference
    {
        public float Y, VY;
        public bool Grounded;

        public void Step()
        {
            VY += (float)(Ft * G * 1.0f);
            Y += VY * Ft;
            float ty = Y + (Height / 2) - FloorCorrection;
            bool first = true;
            while (ty >= FloorY)
            {
                Grounded = true;
                VY = 0f;
                ty--;
                first = false;
            }
            Y = ty + FloorCorrection - (Height / 2);
            if (first) Grounded = false;
        }
    }

    [Fact]
    public void PortedConstantsMatchTheOriginal()
    {
        Assert.Equal(High, PhonoJackPlayer.XAccelerationHigh);
        Assert.Equal(Low, PhonoJackPlayer.XAccelerationLow);
        Assert.Equal(Decel, PhonoJackPlayer.XDeceleration);
        Assert.Equal(MaxX, PhonoJackPlayer.MaxXSpeed);
        Assert.Equal(RunBreakout, PhonoJackPlayer.RunSpeed);
        Assert.Equal(JumpAcc, PhonoJackPlayer.JumpAcceleration);
        Assert.Equal(WallJumpX, PhonoJackPlayer.WallJumpXInstantSpeed);
        Assert.Equal(MaxJumpAccTime, PhonoJackPlayer.MaxJumpAccTime);
        Assert.Equal(4, PhonoJackPlayer.MaxDistanceToRedWall);
        Assert.Equal(ConfirmJump, PhonoJackPlayer.FramesToConfirmJump);
        Assert.Equal(ConfirmJumpAnimation, PhonoJackPlayer.FramesToConfirmJumpAnimation);
        Assert.Equal(Width, PhonoJackPlayer.CollisionWidth);
        Assert.Equal(Height, PhonoJackPlayer.CharacterHeight);
        Assert.Equal(42, PhonoJackPlayer.LengthOfFeetCheck); // (int)(0.4f * 105), PhonoJackPlatformer.cs:246
        Assert.Equal(G, PhonoJackPlayer.Gravity);
        Assert.Equal(FloorCorrection, PhonoJackPlayer.FloorCorrection);
        Assert.Equal(50f, PhonoJackPlayer.MaxFrameTime);
        Assert.Equal(0.5f, PhonoJackPlayer.StickyWallGravityFactor);
        Assert.Equal(50, PhonoJackPlayer.JumpingMsBetweenFrames); // the Running node's value, PhonoJackPlatformer.cs:226
    }

    [Fact]
    public void TunedAirAccelerationAndJumpImpulseAreExactMultiplesOfTheOriginal()
    {
        // Operator tuning, 2026-11-28: x3 / x1.5 of the PhonoJack.xml values (OriginalAir, OriginalJumpInstant above).
        Assert.Equal(Air, PhonoJackPlayer.XAccelerationAir);
        Assert.Equal(JumpInstant, PhonoJackPlayer.JumpInstantSpeed);

        // Compared as the decimal values written in the XML and the source: float -> decimal keeps 7
        // significant digits, so 0.0005f -> 0.0005m and 1.8f -> 1.8m exactly. (In float, 1.2f * 1.5f
        // is one ulp above 1.8f, so a float product could not be compared exactly.)
        Assert.Equal((decimal)OriginalAir * 3m, (decimal)PhonoJackPlayer.XAccelerationAir);
        Assert.Equal((decimal)OriginalJumpInstant * 1.5m, (decimal)PhonoJackPlayer.JumpInstantSpeed);
        Assert.Equal(0.0015m, (decimal)PhonoJackPlayer.XAccelerationAir);
        Assert.Equal(1.8m, (decimal)PhonoJackPlayer.JumpInstantSpeed);
    }

    [Fact]
    public void FrameTimeIsTheFloatMillisecondsCappedAt50()
    {
        var p = new PhonoJackPlayer(Floor, WorldW, WorldH, 200f, 100f);
        p.Update(0.5f, None); // 500 ms capped to 50: one gravity step of 50 ms
        Assert.Equal(50f * G, p.YSpeed, 6);
        Assert.Equal(100f + 50f * G * 50f, p.WorldY, 3);
    }

    [Fact]
    public void StandingStillFor2SecondsKeepsXAndStaysWithin1PxAndStationary()
    {
        var p = OnFloor();
        float x0 = p.WorldX, y0 = p.WorldY;
        for (int i = 0; i < 120; i++)
        {
            p.Update(Dt, None);
            Assert.Equal(x0, p.WorldX);
            // The original's floor walk-back moves a standing player by under 1 px (see FloorReference).
            Assert.True(Math.Abs(p.WorldY - y0) < 1f, $"step {i}: y {p.WorldY} vs {y0}");
            Assert.Equal(PhonoJackPlayerState.Stationary, p.State);
            Assert.Equal(0f, p.XSpeed);
        }
    }

    [Fact]
    public void HoldingRightReachesMaxSpeedInTheOriginalsTimeAndReleasingDecelerates()
    {
        var p = OnFloor();
        SettleForPress(p);
        var floor = new FloorReference { Y = p.WorldY, VY = p.YSpeed, Grounded = p.Grounded };

        // The plain rule ignoring the floor's airborne updates: first step low+decel, then low.
        int plainSteps = 1 + (int)Math.Ceiling((MaxX - Ft * (Low + Decel)) / (Ft * Low));

        // Reference: the same rule on grounded updates, the air rate on the original's single
        // airborne updates (BasePlatformerCharacter.cs:338 clears grounded when the first feet row is clear).
        float rx = 0f;
        int refSteps = -1;
        for (int n = 1; n <= 1000 && refSteps < 0; n++)
        {
            floor.Step();
            if (floor.Grounded) rx += rx > 0 ? Ft * Low : Ft * (Low + Decel); // PhonoJackPlatformer.cs:693-703
            else rx += Ft * Air;                                                 // :711
            if (rx > MaxX) rx = MaxX;                                            // :742-745
            if (rx >= MaxX) refSteps = n;
        }

        int steps = -1, airborne = 0;
        for (int n = 1; n <= 1000 && steps < 0; n++)
        {
            float before = p.XSpeed;
            p.Update(Dt, RightHeld);
            float inc = p.Grounded ? (before > 0 ? Ft * Low : Ft * (Low + Decel)) : Ft * Air;
            if (!p.Grounded) airborne++;
            if (n == 1) Assert.True(p.Grounded, "first push should be on the ground");
            Assert.Equal(Math.Min(before + inc, MaxX), p.XSpeed, 5);
            if (p.XSpeed >= MaxX) steps = n;
        }

        Assert.True(steps > 0);
        Assert.True(Math.Abs(steps - refSteps) <= 1,
            $"reached {MaxX} after {steps} steps; reference {refSteps}; plain rule {plainSteps}; airborne updates {airborne}");

        // Release: xdeceleration * frametime per grounded update (PhonoJackPlatformer.cs:724-737).
        int plainDecel = (int)Math.Ceiling(MaxX / (Decel * Ft));
        floor = new FloorReference { Y = p.WorldY, VY = p.YSpeed, Grounded = p.Grounded };
        rx = MaxX;
        int refDecel = -1;
        for (int n = 1; n <= 1000 && refDecel < 0; n++)
        {
            floor.Step();
            if (floor.Grounded)
            {
                rx -= Decel * Ft;
                if (rx < 0f) rx = 0f;
            }
            if (rx == 0f) refDecel = n;
        }

        int decelSteps = -1;
        for (int n = 1; n <= 1000 && decelSteps < 0; n++)
        {
            float before = p.XSpeed;
            p.Update(Dt, None);
            float expected = p.Grounded ? Math.Max(0f, before - Decel * Ft) : before;
            Assert.Equal(expected, p.XSpeed, 5);
            if (p.XSpeed == 0f) decelSteps = n;
        }
        Assert.True(Math.Abs(decelSteps - refDecel) <= 1, $"stopped after {decelSteps}; reference {refDecel}; plain rule {plainDecel}");
    }

    /// <summary>
    /// Holds right on the settled floor, with or without the fast button, until max speed. Checks
    /// every step against the original's rule: on the ground xaccelerationhigh (or low), plus
    /// xdeceleration from rest (PhonoJackPlatformer.cs:655-703); xaccelerationair on the floor's
    /// single airborne updates (:711). boolhighacc is set at the end of ProcessInput (:829-831), so the
    /// first fast update still uses the low rate.
    /// </summary>
    private static int StepsToMaxSpeed(bool fast)
    {
        var p = OnFloor();
        SettleForPress(p);
        var input = new PhonoJackPlayerInput { Right = true, FastDown = fast };
        for (int n = 1; n <= 1000; n++)
        {
            float before = p.XSpeed;
            p.Update(Dt, n == 1 ? input with { FastPressed = fast } : input);
            float acc = fast && n > 1 ? High : Low;
            float inc = p.Grounded ? (before > 0 ? Ft * acc : Ft * (acc + Decel)) : Ft * Air;
            if (n == 1) Assert.True(p.Grounded, "first push should be on the ground");
            Assert.Equal(Math.Min(before + inc, MaxX), p.XSpeed, 5);
            if (p.XSpeed >= MaxX) return n;
        }
        Assert.Fail("max speed not reached");
        return -1;
    }

    [Fact]
    public void HoldingFastReachesMaxSpeedSoonerWithTheOriginalsHighAcceleration()
    {
        int slow = StepsToMaxSpeed(fast: false);
        int fast = StepsToMaxSpeed(fast: true);
        Assert.True(fast < slow, $"fast {fast} steps, normal {slow}");
    }

    [Fact]
    public void RunningOnAFlatFloorFor600UpdatesNeverDrawsTheJumpSheet()
    {
        var p = OnFloor();
        int airborne = 0;
        for (int n = 1; n <= 600; n++)
        {
            p.Update(Dt, RightHeld);
            if (n > 1 && !p.Grounded) airborne++; // update 1 is the spawn's own first fall
            Assert.NotEqual(PhonoJackSheet.Jump, p.Sheet);
            Assert.NotEqual(PhonoJackSheet.Slide, p.Sheet);
            Assert.NotEqual(PhonoJackPlayerState.Jumping, p.State);
        }
        Assert.True(p.XSpeed >= MaxX, $"xspeed {p.XSpeed}");
        Assert.Equal(PhonoJackSheet.Run, p.Sheet);
        // The run must have hit the one-update airborne case the sheet has to ignore.
        Assert.True(airborne > 0, "never airborne: the flicker case was not exercised");
    }

    /// <summary>
    /// The jump as the original integrates it after the press update: gravity, move, then (held) the
    /// boost from the update that confirms the jump (10th airborne update, PhonoJackPlatformer.cs:477-478,
    /// :753, :807-819), adding (int)frametime to a timer until it reaches 250 ms. Returns the lowest y.
    /// </summary>
    private static float ReferenceApex(float y0, bool held)
    {
        float y = y0, vy = -JumpInstant, apex = y0;
        int timer = 0;
        bool still = true;
        for (int n = 1; n < 300; n++)
        {
            vy += (float)(Ft * G * 1.0f);
            y += vy * Ft;
            apex = Math.Min(apex, y);
            if (held && n >= ConfirmJump && still)
            {
                timer += (int)Ft;
                if (timer < MaxJumpAccTime) vy -= JumpAcc * Ft;
                else still = false;
            }
            if (vy > 0 && y > y0) break;
        }
        return apex;
    }

    /// <summary>Jumps from the settled floor; jump held for <paramref name="holdSteps"/> updates after the press.</summary>
    private static (float Y0, float Apex) Jump(int holdSteps)
    {
        var p = OnFloor();
        SettleForPress(p);
        p.Update(Dt, new PhonoJackPlayerInput { JumpDown = true, JumpPressed = true });
        Assert.Equal(-JumpInstant, p.YSpeed);
        Assert.False(p.Grounded);
        Assert.Equal(PhonoJackPlayerState.Jumping, p.State);
        float y0 = p.WorldY, apex = y0;

        for (int n = 1; n < 300; n++)
        {
            var input = n <= holdSteps ? new PhonoJackPlayerInput { JumpDown = true }
                : n == holdSteps + 1 ? new PhonoJackPlayerInput { JumpReleased = true }
                : None;
            p.Update(Dt, input);
            apex = Math.Min(apex, p.WorldY);
            if (p.Grounded) break;
        }
        return (y0, apex);
    }

    [Fact]
    public void HeldJumpGoesHigherThanATapAndBothMatchTheOriginalsIntegration()
    {
        var (tapY0, tapApex) = Jump(holdSteps: 0);
        // Held well past the 250 ms window and past the apex (about 40 updates with the 1.8 impulse),
        // released before landing (about 75 updates).
        var (heldY0, heldApex) = Jump(holdSteps: 50);

        float tapRef = ReferenceApex(tapY0, held: false);
        float heldRef = ReferenceApex(heldY0, held: true);

        Assert.True(Math.Abs(tapApex - tapRef) <= 1f, $"tap apex {tapApex}, reference {tapRef}");
        Assert.True(Math.Abs(heldApex - heldRef) <= 1f, $"held apex {heldApex}, reference {heldRef}");
        Assert.True(heldY0 - heldApex > tapY0 - tapApex, $"held rise {heldY0 - heldApex}, tap rise {tapY0 - tapApex}");
    }

    [Fact]
    public void WallSlideClampsTheFallAndAWallJumpPushesAway()
    {
        var p = new PhonoJackPlayer(RightWall, WorldW, WorldH, 578f, 200f);
        // Halved gravity with the every-other-update stop (PhonoJackPlatformer.cs:890, :897-905):
        // end-of-update yspeed is 0 or one half-gravity step.
        float slideMax = (float)(Ft * G * 0.5f);
        bool seen = false;
        int onWall = 0;
        for (int i = 0; i < 120; i++)
        {
            p.Update(Dt, RightHeld);
            if (p.IsNextToStickyWall) seen = true;
            if (!seen) continue;
            onWall++;
            Assert.True(p.IsNextToStickyWall, $"step {i}: left the wall");
            Assert.Equal(PhonoJackPlayer.Right, p.WallSide);
            // 1e-6 relative: float rounding only; the value is computed with the same operations.
            Assert.True(p.YSpeed <= slideMax * (1f + 1e-6f), $"step {i}: yspeed {p.YSpeed} > {slideMax}");
            Assert.False(p.Grounded);
        }
        Assert.True(onWall > 100);

        // Wall jump (PhonoJackPlatformer.cs:782-800), still pushing into the wall.
        float xWall = p.WorldX;
        p.Update(Dt, new PhonoJackPlayerInput { Right = true, JumpDown = true, JumpPressed = true });
        Assert.Equal(-WallJumpX, p.XSpeed);
        Assert.Equal(-JumpInstant, p.YSpeed);
        Assert.True(p.FacingLeft);
        Assert.Equal(PhonoJackPlayerState.Jumping, p.State);

        // Each update moves by the speed so far, then holding right adds the air acceleration
        // (position before input, PhonoJackPlatformer.cs:286-293, :710-712).
        float last = p.WorldX, vx = -WallJumpX, reference = 0f;
        for (int i = 0; i < 10; i++)
        {
            p.Update(Dt, new PhonoJackPlayerInput { Right = true, JumpDown = true });
            reference -= vx * Ft;
            vx += Ft * Air;
            Assert.Equal(vx, p.XSpeed, 5);
            Assert.True(p.WorldX < last, $"step {i}: x {p.WorldX} not left of {last}");
            Assert.False(p.IsNextToStickyWall);
            last = p.WorldX;
        }
        // About 48 px with the x3 air acceleration (60 px with the original's). 1 px covers float
        // rounding over the 10 steps and the press update's own (blocked) move into the wall.
        Assert.True(xWall - p.WorldX > reference - 1f, $"moved {xWall - p.WorldX} px from the wall; reference {reference}");
    }

    [Fact]
    public void LeftWallSlideAlsoClampsAndJumpsRight()
    {
        var p = new PhonoJackPlayer(LeftWall, WorldW, WorldH, 422f, 200f);
        float slideMax = (float)(Ft * G * 0.5f);
        for (int i = 0; i < 40; i++) p.Update(Dt, LeftHeld);
        Assert.True(p.IsNextToStickyWall);
        Assert.Equal(PhonoJackPlayer.Left, p.WallSide);
        for (int i = 0; i < 20; i++)
        {
            p.Update(Dt, LeftHeld);
            Assert.True(p.YSpeed <= slideMax * (1f + 1e-6f));
        }
        p.Update(Dt, new PhonoJackPlayerInput { Left = true, JumpDown = true, JumpPressed = true });
        Assert.Equal(WallJumpX, p.XSpeed);
        Assert.Equal(-JumpInstant, p.YSpeed);
        Assert.False(p.FacingLeft);
        float x = p.WorldX;
        p.Update(Dt, None);
        Assert.True(p.WorldX > x);
    }

    [Fact]
    public void SheetPerStateFollowsTheOriginalsDrawMapping()
    {
        // Stationary -> PhonoStand (PhonoJackPlatformer.cs:308-318).
        var p = OnFloor();
        for (int i = 0; i < 5; i++) p.Update(Dt, None);
        Assert.Equal(PhonoJackPlayerState.Stationary, p.State);
        Assert.Equal(PhonoJackSheet.Stand, p.Sheet);
        Assert.InRange(p.Frame, 0, 2);
        Assert.False(p.Flip);
        Assert.Equal("PhonoJack/sprites/phonojack/PhonoStand_105x135", PhonoJackPlayer.AssetFor(p.Sheet));

        // Walking (|xspeed| <= 0.6) -> PhonoWalk (:319-330).
        Step(p, RightHeld, () => p.State == PhonoJackPlayerState.Walking, 10);
        Assert.Equal(PhonoJackSheet.Walk, p.Sheet);
        Assert.InRange(p.Frame, 0, 9);
        Assert.False(p.Flip);
        Assert.Equal("PhonoJack/sprites/phonojack/PhonoWalk_105x135", PhonoJackPlayer.AssetFor(p.Sheet));

        // Running (> 0.6) -> PhonoRun (:342-352).
        Step(p, RightHeld, () => p.State == PhonoJackPlayerState.Running, 400);
        Assert.True(p.XSpeed > RunBreakout);
        Assert.Equal(PhonoJackSheet.Run, p.Sheet);
        Assert.InRange(p.Frame, 0, 9);
        Assert.Equal("PhonoJack/sprites/phonojack/PhonoRun_105x135", PhonoJackPlayer.AssetFor(p.Sheet));

        // Reversing while still moving right -> PhonoSkid, flipped the other way (:353-361).
        Step(p, LeftHeld, () => p.Sheet == PhonoJackSheet.Skid, 5);
        Assert.True(p.XSpeed > 0f);
        Assert.True(p.FacingLeft);
        Assert.True(p.Skidding);
        Assert.False(p.Flip); // facing left skids unflipped
        Assert.InRange(p.Frame, 0, 2);
        Assert.Equal("PhonoJack/sprites/phonojack/PhonoSkid_105x135", PhonoJackPlayer.AssetFor(p.Sheet));
    }

    [Fact]
    public void JumpSheetUsesRisingThenArcThenFallingFrames()
    {
        var p = OnFloor();
        SettleForPress(p);
        p.Update(Dt, new PhonoJackPlayerInput { JumpDown = true, JumpPressed = true });
        p.Update(Dt, new PhonoJackPlayerInput { JumpReleased = true });

        bool rising = false, arc = false, falling = false;
        for (int n = 0; n < 200 && !p.Grounded; n++)
        {
            Assert.Equal(PhonoJackPlayerState.Jumping, p.State);
            Assert.Equal(PhonoJackSheet.Jump, p.Sheet);
            Assert.Equal("PhonoJack/sprites/phonojack/PhonoJump_105x135", PhonoJackPlayer.AssetFor(p.Sheet));
            if (!p.ReachedPeak)
            {
                rising = true; // :394-399
                Assert.Equal(p.JumpFrame, p.Frame);
                Assert.InRange(p.Frame, 0, 2);
            }
            else if (!p.FinishedArc)
            {
                arc = true; // :403-408
                Assert.Equal(p.ArcFrame + 1, p.Frame);
                Assert.InRange(p.Frame, 1, 3);
            }
            else
            {
                falling = true; // :412-416: (2 * 3 + 3 - 1) - currentjumpframe
                Assert.Equal(8 - p.JumpFrame, p.Frame);
                Assert.InRange(p.Frame, 6, 8);
            }
            Assert.False(p.Flip);
            p.Update(Dt, None);
        }
        Assert.True(rising && arc && falling, $"rising {rising}, arc {arc}, falling {falling}");
    }

    [Fact]
    public void JumpingBesideAStickyWallUsesTheSlideSheet()
    {
        // Wall on the right: flipped (:372-377).
        var p = new PhonoJackPlayer(RightWall, WorldW, WorldH, 578f, 200f);
        for (int i = 0; i < ConfirmJumpAnimation + 5; i++) p.Update(Dt, RightHeld);
        Assert.Equal(PhonoJackPlayerState.Jumping, p.State);
        Assert.True(p.IsNextToStickyWall);
        Assert.Equal(PhonoJackSheet.Slide, p.Sheet);
        Assert.True(p.Flip);
        Assert.InRange(p.Frame, 0, 2);
        Assert.Equal("PhonoJack/sprites/phonojack/PhonoSlide_105x135", PhonoJackPlayer.AssetFor(p.Sheet));

        // Wall on the left: unflipped (:379-385).
        var q = new PhonoJackPlayer(LeftWall, WorldW, WorldH, 422f, 200f);
        for (int i = 0; i < ConfirmJumpAnimation + 5; i++) q.Update(Dt, LeftHeld);
        Assert.Equal(PhonoJackSheet.Slide, q.Sheet);
        Assert.False(q.Flip);
    }

    [Fact]
    public void FallingOffWithoutJumpingTakes20UpdatesToShowTheJumpSheet()
    {
        // :481-491: the Jumping animation waits framestoconfirmjumpanimation airborne updates.
        var p = new PhonoJackPlayer(Floor, WorldW, WorldH, 200f, 100f);
        for (int i = 1; i < ConfirmJumpAnimation; i++)
        {
            p.Update(Dt, None);
            Assert.Equal(PhonoJackSheet.Stand, p.Sheet);
        }
        p.Update(Dt, None); // 20th sets the confirm
        p.Update(Dt, None); // 21st switches the state
        Assert.Equal(PhonoJackSheet.Jump, p.Sheet);
    }

    [Fact]
    public void ProbeLoopsEndOutsideTheWorld()
    {
        // Solid everywhere inside the world: the walk-back loops stop at the world edge.
        static uint AllSolid(float x, float y) => Outside(x, y) ? OffGrid : Solid;
        var p = new PhonoJackPlayer(AllSolid, 300, 300, 150f, 150f);
        for (int i = 0; i < 30; i++) p.Update(Dt, new PhonoJackPlayerInput { Right = true, JumpDown = i % 2 == 0 });
        Assert.InRange(p.WorldY, 0f, 300f);
        Assert.InRange(p.WorldX, 0f, 300f);
    }

    private static void Step(PhonoJackPlayer p, PhonoJackPlayerInput input, Func<bool> until, int max)
    {
        for (int i = 0; i < max; i++)
        {
            p.Update(Dt, input);
            if (until()) return;
        }
        Assert.Fail($"condition not reached in {max} steps (state {p.State}, sheet {p.Sheet}, xspeed {p.XSpeed})");
    }
}
