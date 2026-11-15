using System.Numerics;
using XnaDemos.Demos.GoodOleGolf;

namespace XnaDemos.Tests.GoodOleGolf;

public class SwingControlTests
{
    private const float DtMs = 1000f / 60f;
    private const double Tol = 1e-4;

    [Fact]
    public void ConstantsMatchTheOriginal()
    {
        Assert.Equal((float)(Math.PI * 0.85f), NormalSwing.MaxAngle);   // SwingControl.cs:61
        Assert.Equal(1000.0f, NormalSwing.TimeForMaximum);              // SwingControl.cs:62
        Assert.Equal(300.0f, NormalSwing.TimeForHalfSwing);             // SwingControl.cs:68
        Assert.Equal(25.0f, NormalSwing.HitPowerScaler);                // GlobalVariables.cs:36
    }

    [Fact]
    public void A5_SwingAnglesAt0_150_300_600Ms()
    {
        // Full force, direction +1. Pull back (SwingControl.cs:156) for t = 0..300, then the down
        // swing (:173) restarts its clock, so t = 600 from the start is s = 300.
        Assert.Equal(0.0, NormalSwing.PullBackAngle(0f, 1f, 1f), Tol);
        Assert.Equal(0.425 * Math.PI, NormalSwing.PullBackAngle(150f, 1f, 1f), Tol);
        Assert.Equal(0.85 * Math.PI, NormalSwing.PullBackAngle(300f, 1f, 1f), Tol);
        Assert.Equal(0.85 * Math.PI, NormalSwing.DownSwingAngle(0f, 1f, 1f), Tol);
        Assert.Equal(0.0, NormalSwing.DownSwingAngle(300f, 1f, 1f), Tol);

        // Direction and force scale the angle.
        Assert.Equal(-0.5 * 0.425 * Math.PI, NormalSwing.PullBackAngle(150f, 0.5f, -1f), Tol);
        // Follow through (:200) ends at -maxangle, and held high (:204) has no direction.
        Assert.Equal(-0.85 * Math.PI, NormalSwing.UpSwingAngle(300f, 1f, 1f), Tol);
        Assert.Equal(-0.85 * Math.PI, NormalSwing.HeldHighAngle(1f), Tol);
    }

    [Fact]
    public void A5_PowerBarIsATriangleWaveBetween0And1000()
    {
        var swing = new NormalSwing();
        var at = new Vector2(100, 100);

        swing.Update(DtMs, true, true, at);          // press: Nothing -> Pressing, direction 0
        Assert.Equal(SwingState.Pressing, swing.State);
        Assert.Equal(0f, swing.TimeHeld);

        swing.Update(DtMs, false, true, at);         // first held step clamps to 0 and flips to +1
        Assert.Equal(0f, swing.TimeHeld);

        var values = new List<float>();
        for (int i = 0; i < 300; i++)
        {
            swing.Update(DtMs, false, true, at);
            values.Add(swing.TimeHeld);
        }

        Assert.All(values, v => Assert.InRange(v, 0f, 1000f));

        // Rises by one step's ms each step until it clamps at exactly 1000 (~60 steps).
        for (int i = 0; i < 30; i++) Assert.Equal((i + 1) * DtMs, values[i], 0.01f);
        int top = 0;
        while (values[top + 1] >= values[top]) top++;
        Assert.Equal(1000f, values[top]);
        Assert.InRange(top, 55, 65);
        for (int i = 1; i <= top; i++) Assert.True(values[i] >= values[i - 1], $"not rising at {i}");

        // Then falls by one step's ms each step (the clamp step may be shorter) to exactly 0.
        for (int i = top + 1; i <= top + 30; i++) Assert.Equal(DtMs, values[i - 1] - values[i], 0.01f);
        int bottom = top + 1;
        while (values[bottom + 1] <= values[bottom]) bottom++;
        Assert.Equal(0f, values[bottom]);
        Assert.InRange(bottom - top, 55, 65);
        for (int i = top + 1; i <= bottom; i++)
            Assert.InRange(values[i - 1] - values[i], 0f, DtMs + 0.01f);

        // And rises again from 0.
        Assert.Equal(DtMs, values[bottom + 1], 0.01f);
    }

    [Fact]
    public void ReleaseSetsForceFromTimeHeldAndLaunchesAlongTheDrag()
    {
        var swing = new NormalSwing();
        var start = new Vector2(100, 100);
        var end = new Vector2(130, 140);                // drag (30, 40): unit (0.6, 0.8)

        swing.Update(DtMs, true, true, start);
        for (int i = 0; i < 31; i++) swing.Update(DtMs, false, true, end);
        float held = swing.TimeHeld;
        Assert.InRange(held, 400f, 600f);

        swing.Update(DtMs, false, false, end);         // release -> Flicking
        Assert.Equal(SwingState.Flicking, swing.State);
        swing.Update(DtMs, false, false, end);         // Flicking -> Firing
        Assert.Equal(SwingState.Firing, swing.State);
        Assert.Equal(held / 1000f, swing.ShotForce);

        int guard = 0;
        while (!swing.HasInitialSwingFinished && guard++ < 200) swing.Update(DtMs, false, false, end);
        Assert.True(swing.HasInitialSwingFinished);
        Assert.Equal(SwingState.Fired, swing.State);

        var expected = new Vector2(0.6f, 0.8f) * 25f * swing.ShotForce;
        Assert.Equal(expected.X, swing.BallLaunchVelocity.X, 1e-4f);
        Assert.Equal(expected.Y, swing.BallLaunchVelocity.Y, 1e-4f);

        // Follow through then held high.
        guard = 0;
        while (swing.StillFinishingSwing && guard++ < 200) swing.Update(DtMs, false, false, end);
        Assert.False(swing.StillFinishingSwing);
        Assert.Equal(NormalSwing.HeldHighAngle(swing.ShotForce), swing.ArmAngle);
    }

    [Fact]
    public void ZeroDragLaunchesWithZeroVelocityNotNaN()
    {
        var swing = new NormalSwing();
        var at = new Vector2(200, 200);
        swing.Update(DtMs, true, true, at);
        for (int i = 0; i < 20; i++) swing.Update(DtMs, false, true, at);
        int guard = 0;
        while (!swing.HasInitialSwingFinished && guard++ < 200) swing.Update(DtMs, false, false, at);
        Assert.Equal(Vector2.Zero, swing.BallLaunchVelocity);
    }
}
