using System.Numerics;
using XnaDemos.Demos.CarHandling.Model;

namespace XnaDemos.Tests.CarHandling;

/// <summary>
/// Acceptance 3-6 for the car model (headless, no assets). Acceptance 1-2 are in
/// TorqueCurveTests and FrictionSlipModelTests; acceptance 7 is the project's dotnet test run.
/// </summary>
public class CarModelTests
{
    private const float Dt = 1f / 60f;

    private static readonly BodyState Rest = new(new Vector2(100f, 50f), 0f, Vector2.Zero, 0f);

    private static Vector2 ToCarFrame(Vector2 world, float rotation) => CarFrame.Rotate(world, -rotation);

    private static void AssertAllZero(WheelImpulse[] impulses, CarModel car, string when)
    {
        Assert.Equal(4, impulses.Length);
        for (int w = 0; w < 4; w++)
        {
            Assert.True(impulses[w].Impulse.X == 0f && impulses[w].Impulse.Y == 0f,
                $"{when}: wheel {w} impulse {impulses[w].Impulse}");
        }
        Assert.True(car.CentreImpulse.X == 0f && car.CentreImpulse.Y == 0f, $"{when}: centre impulse {car.CentreImpulse}");
    }

    // ---- Acceptance 3 ----

    [Fact]
    public void StationaryCarWithNoInputGivesZeroImpulses()
    {
        var car = new CarModel();
        var input = default(CarInput);
        for (int i = 0; i < 120; i++)
        {
            var impulses = car.Step(Dt, input, Rest);
            AssertAllZero(impulses, car, $"step {i + 1}");
        }
        Assert.Equal(1000f, car.Rpm);
        Assert.Equal(0, car.GearIndex);
    }

    [Fact]
    public void ClutchEngagedOnlyStillGivesZeroOnTheFirstStep()
    {
        // A pad at rest is clutch engaged (Game1.cs:462); the idling engine only reaches the
        // wheels from the second step, so only the first step is zero.
        var car = new CarModel();
        var impulses = car.Step(Dt, new CarInput(0f, 0f, 0f, 1f, false, false, false), Rest);
        AssertAllZero(impulses, car, "first step");
    }

    [Fact]
    public void WheelPointsAreTheWorldWheelCentres()
    {
        var car = new CarModel();
        var body = new BodyState(new Vector2(10f, 20f), MathF.PI / 2f, Vector2.Zero, 0f);
        var impulses = car.Step(Dt, default, body);
        for (int w = 0; w < 4; w++)
        {
            Vector2 expected = body.Position + CarFrame.Rotate(CarModel.WheelOffsets[w], body.Rotation);
            Assert.True(Vector2.Distance(expected, impulses[w].Point) < 1e-5f, $"wheel {w}: {impulses[w].Point} vs {expected}");
        }
        // FL is ahead and to the left: offsets (+L/2, -W/2) (Car.cs:351).
        Assert.True(CarModel.WheelOffsets[0].X > 0f && CarModel.WheelOffsets[0].Y < 0f);
        Assert.True(CarModel.WheelOffsets[3].X < 0f && CarModel.WheelOffsets[3].Y > 0f);
    }

    // ---- Acceptance 4 ----

    [Fact]
    public void FullThrottleInFirstFromRestPushesRearWheelsForward()
    {
        var car = new CarModel();
        var input = new CarInput(Throttle: 1f, Brake: 0f, Steering: 0f, Clutch: 1f, ShiftUp: false, ShiftDown: false, Reverse: false);
        WheelImpulse[]? impulses = null;
        int steps = 0;
        while (true)
        {
            Assert.True(steps < 10, "No non-zero impulse within 10 steps.");
            impulses = car.Step(Dt, input, Rest);
            steps++;
            if (impulses.Any(i => i.Impulse != Vector2.Zero)) break;
        }
        Assert.Equal(0, car.GearIndex);

        for (int w = 2; w <= 3; w++)
        {
            Vector2 local = ToCarFrame(impulses[w].Impulse, Rest.Rotation);
            Assert.True(local.X > 0f, $"rear wheel {w} car-local impulse {local} is not forward");
            // 5% (from the plan): the only lateral part comes from the yaw the RL impulse gives the
            // working body before RR reads it (Car.cs:546); worked out by hand at about 0.6% of the
            // forward part (provisional, not measured from a run).
            Assert.True(MathF.Abs(local.Y) <= 0.05f * MathF.Abs(local.X), $"rear wheel {w} car-local impulse {local} is not near-zero lateral");
        }
    }

    // ---- Acceptance 5 ----

    [Theory]
    [InlineData(0f)]
    [InlineData(MathF.PI / 2f)]
    public void SteeringLeftAtSpeedTurnsTheCarLeft(float heading)
    {
        var car = new CarModel();
        var body = new BodyState(new Vector2(300f, 200f), heading,
            new Vector2(MathF.Cos(heading), MathF.Sin(heading)) * 20f, 0f);

        // Warm up so the wheels roll at road speed (clutch out, no throttle).
        var coast = new CarInput(0f, 0f, 0f, 0f, false, false, false);
        for (int i = 0; i < 120; i++) car.Step(Dt, coast, body);

        var steerLeft = coast with { Steering = -1f };
        var impulses = car.Step(Dt, steerLeft, body);

        float yaw = 0f;
        for (int w = 0; w <= 1; w++)
        {
            Vector2 local = ToCarFrame(impulses[w].Impulse, heading);
            Assert.True(local.Y < 0f, $"heading {heading}: front wheel {w} car-local impulse {local} is not to the left");
            yaw += CarFrame.Cross(impulses[w].Point - body.Position, impulses[w].Impulse);
        }
        // Negative yaw = counter-clockwise on a y-down screen = turning left.
        Assert.True(yaw < 0f, $"heading {heading}: front yaw torque {yaw} does not turn left");
    }

    // ---- Acceptance 6 ----

    [Fact]
    public void ThirtySecondDriveThroughTheGearsStaysFinite()
    {
        var car = new CarModel { Transmission = CarTransmission.Manual };
        float m = CarModel.Mass;
        float inertia = CarModel.Inertia;
        Assert.Equal(620f, m);
        Assert.True(inertia > 0f);

        Vector2 x = new(1000f * CarModel.MetresPerPixel, 1000f * CarModel.MetresPerPixel);
        float rot = -MathF.PI / 2f; // Config.cs:37 starting rotation
        Vector2 v = Vector2.Zero;
        float w = 0f;

        const int steps = 1800; // 30 s at 60 Hz
        // Upper rpm bound: the original floors rpm at 1000 (Car.cs:508-512) but has no ceiling;
        // torque is 0 above 19000. 19000 * 1.1 is provisional (not derived from a run).
        const float rpmCeiling = 19000f * 1.1f;
        for (int i = 0; i < steps; i++)
        {
            float t = i * Dt;
            bool shiftUp = i > 0 && i % 240 == 0 && i <= 1440; // 4, 8, 12, 16, 20, 24 s
            float steer = (t >= 10f && t < 12f) ? 0.1f : 0f;
            var input = new CarInput(Throttle: 1f, Brake: 0f, Steering: steer, Clutch: 1f, ShiftUp: shiftUp, ShiftDown: false, Reverse: false);

            var body = new BodyState(x, rot, v, w);
            var impulses = car.Step(Dt, input, body);

            Vector2 sum = car.CentreImpulse;
            float torque = 0f;
            foreach (var imp in impulses)
            {
                Assert.True(Finite(imp.Impulse) && Finite(imp.Point), $"step {i}: impulse {imp}");
                sum += imp.Impulse;
                torque += CarFrame.Cross(imp.Point - x, imp.Impulse);
            }
            v += sum / m;
            w += torque / inertia;
            x += v * Dt;
            rot += w * Dt;

            Assert.True(float.IsFinite(car.Rpm), $"step {i}: rpm {car.Rpm}");
            Assert.InRange(car.Rpm, 1000f, rpmCeiling);
            Assert.True(Finite(car.CentreImpulse), $"step {i}: centre impulse {car.CentreImpulse}");
            for (int k = 0; k < 4; k++)
            {
                Assert.True(float.IsFinite(car.WheelLoad[k]), $"step {i}: load {k} {car.WheelLoad[k]}");
                Assert.True(Finite(car.WheelSlip[k]), $"step {i}: slip {k} {car.WheelSlip[k]}");
                Assert.True(float.IsFinite(car.WheelAngularVelocity[k]), $"step {i}: wheel spin {k} {car.WheelAngularVelocity[k]}");
            }
            Assert.True(Finite(x) && Finite(v) && float.IsFinite(rot) && float.IsFinite(w),
                $"step {i}: body x {x} v {v} rot {rot} w {w}");
            Assert.True(float.IsFinite(car.SpeedMs) && float.IsFinite(car.SpeedMph));
        }

        Assert.Equal(6, car.GearIndex);
    }

    private static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);

    // ---- Shape ----

    [Fact]
    public void StepUsesAtMostAThirtiethOfASecond()
    {
        // Game1.cs:306: a long frame integrates as 1/30 s, so a 1 s frame and a 1/30 s frame agree.
        var slow = new CarModel();
        var capped = new CarModel();
        var input = new CarInput(1f, 0f, 0f, 1f, false, false, false);
        for (int i = 0; i < 5; i++)
        {
            var a = slow.Step(1f, input, Rest);
            var b = capped.Step(1f / 30f, input, Rest);
            for (int w = 0; w < 4; w++) Assert.Equal(b[w], a[w]);
            Assert.Equal(capped.Rpm, slow.Rpm);
        }
    }

    [Fact]
    public void ConstantsKeepTheLegacyValues()
    {
        Assert.Equal(52, CarModel.CarHeightPx);
        Assert.Equal(19, CarModel.CarWidthPx);
        Assert.InRange(CarModel.MetresPerPixel, 1.8f / 19f - 1e-6f, 1.8f / 19f + 1e-6f);
        Assert.Equal(620f, CarModel.CarMass);
        Assert.Equal(7, CarModel.NumGears);
        Assert.Equal(7.36f, CarModel.DifferentialRatio);
        Assert.Equal(MathF.PI * 0.125f, CarModel.SteerMaxAngle);
        var car = new CarModel();
        Assert.Equal(CarTransmission.Automatic, car.Transmission); // Car.cs:25
        float mg = 620f * 9.81f;
        for (int k = 0; k < 4; k++) Assert.InRange(car.WheelLoad[k], 0.25f * mg - 0.01f, 0.25f * mg + 0.01f);
    }
}
