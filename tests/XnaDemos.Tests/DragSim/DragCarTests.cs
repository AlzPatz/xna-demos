using System.Globalization;
using XnaDemos.Demos.DragSim.Physics;

namespace XnaDemos.Tests.DragSim;

public class DragCarTests
{
    private const float Dt = 1f / 60f;

    private static readonly DragInput RevInput = new(Throttle: 1f, Brake: 0f, Clutch: 1f, GearUp: false, GearDown: false, Boost: false);
    private static readonly DragInput DriveInput = new(Throttle: 1f, Brake: 0f, Clutch: 0f, GearUp: false, GearDown: false, Boost: false);

    /// <summary>Full throttle with the clutch pressed until rpm reaches 2000 (1st gear, at rest).</summary>
    private static DragCar RevTo2000()
    {
        var car = new DragCar();
        int steps = 0;
        while (car.Rpm < 2000f)
        {
            Assert.True(steps < 600, $"Engine did not reach 2000 rpm in 600 steps (rpm {car.Rpm}).");
            car.Step(Dt, RevInput);
            steps++;
        }
        Assert.Equal(1, car.Gear);
        return car;
    }

    private static void AssertRelative(double expected, double actual, double rel, string what)
    {
        Assert.True(Math.Abs(actual - expected) <= rel * Math.Abs(expected),
            $"{what}: expected {expected}, got {actual} (relative tolerance {rel}).");
    }

    [Fact]
    public void TorqueTableMatchesSurveyValuesAndCsv()
    {
        var car = new DragCar();
        Assert.InRange(car.TorqueAt(0), 386.4f - 0.1f, 386.4f + 0.1f);
        Assert.InRange(car.TorqueAt(3700), 644f - 0.1f, 644f + 0.1f);
        Assert.InRange(car.TorqueAt(6000), 225.4f - 0.1f, 225.4f + 0.1f);

        // TorqueCurve.csv line 11 is the rpm-1 data row ("1,386.539224426589"); line 2 is a parameter row.
        var csv = Path.Combine(HostBoundaryTests.RepoRoot(), "legacy", "CarSim", "DragSimFirstTest", "TorqueCurve.csv");
        var fields = File.ReadAllLines(csv)[10].Split(',');
        Assert.Equal("1", fields[0].Trim());
        double t1 = double.Parse(fields[1].Trim(), CultureInfo.InvariantCulture);
        Assert.InRange((double)car.TorqueAt(1), t1 - 0.1, t1 + 0.1);
    }

    [Fact]
    public void TorqueLookupClampsOutOfRangeRpm()
    {
        var car = new DragCar();
        Assert.Equal(car.TorqueAt(0), car.TorqueAt(-50));
        Assert.Equal(car.TorqueAt(DragCar.MaxRpm), car.TorqueAt(DragCar.MaxRpm + 50));
    }

    [Fact]
    public void ClutchCurveMatchesFormula()
    {
        var car = new DragCar();
        Assert.Equal(0f, car.ClutchFactorAt(0));
        foreach (int s in new[] { 0, 100, 400, 750 })
        {
            double expected = 1 - Math.Exp(-0.065 * s) + 7e-10 * s * s * Math.Exp(0.011 * s);
            Assert.InRange((double)car.ClutchFactorAt(s), expected - 1e-4, expected + 1e-4);
        }
    }

    [Fact]
    public void ClutchDropLaunchKeepsRpmInRangeAndSpeedRising()
    {
        var car = RevTo2000();

        var speeds = new float[121];
        for (int step = 1; step <= 120; step++)
        {
            car.Step(Dt, DriveInput);
            Assert.InRange(car.Rpm, 0f, 6001f);
            speeds[step] = car.Speed;
        }

        // Step 1 dips backwards: from rest the slip ratio is exactly 0, so the zero-slip static branch
        // (CarClass.cs:399-416) runs, stores load x mu as a torque and turns it into a negative road
        // force. That quirk is kept, so monotonic rise is checked from the end of step 1.
        for (int step = 2; step <= 120; step++)
            Assert.True(speeds[step] >= speeds[step - 1],
                $"Speed fell at step {step}: {speeds[step - 1]} -> {speeds[step]}.");
        Assert.True(speeds[120] > speeds[1], $"Speed did not rise: {speeds[1]} -> {speeds[120]}.");
    }

    [Fact]
    public void SixtySecondGearRunStaysFinite()
    {
        var car = RevTo2000();

        for (int step = 0; step < 60 * 60; step++)
        {
            bool gearUp = step > 0 && step % 600 == 0; // t = 10, 20, 30, 40, 50 s
            car.Step(Dt, DriveInput with { GearUp = gearUp });
            AssertAllFinite(car, step);
        }

        Assert.Equal(6, car.Gear);
        Assert.Equal(6, car.GearCount);
    }

    private static void AssertAllFinite(DragCar car, int step)
    {
        var values = new (string Name, float Value)[]
        {
            (nameof(car.Rpm), car.Rpm),
            (nameof(car.Speed), car.Speed),
            (nameof(car.Acceleration), car.Acceleration),
            (nameof(car.FrontWheelAngularVelocity), car.FrontWheelAngularVelocity),
            (nameof(car.RearWheelAngularVelocity), car.RearWheelAngularVelocity),
            (nameof(car.FrontWheelAngle), car.FrontWheelAngle),
            (nameof(car.RearWheelAngle), car.RearWheelAngle),
            (nameof(car.FlywheelAngularVelocity), car.FlywheelAngularVelocity),
            (nameof(car.ClutchAngularVelocity), car.ClutchAngularVelocity),
            (nameof(car.TorqueThroughClutch), car.TorqueThroughClutch),
            (nameof(car.TorqueToRearWheels), car.TorqueToRearWheels),
            (nameof(car.RearWheelSpeedMph), car.RearWheelSpeedMph),
            (nameof(car.ClutchReadout), car.ClutchReadout),
            (nameof(car.BrakeReadout), car.BrakeReadout),
            (nameof(car.SpeedMph), car.SpeedMph),
            (nameof(car.AccelerationMph), car.AccelerationMph),
        };
        foreach (var (name, value) in values)
            Assert.True(float.IsFinite(value), $"{name} = {value} at step {step}.");

        if (car.MaxAvailableTorque is float maxTorque)
            Assert.True(float.IsFinite(maxTorque), $"MaxAvailableTorque = {maxTorque} at step {step}.");
        if (car.TorqueOnFlywheelReadout is float flywheelTorque)
            Assert.True(float.IsFinite(flywheelTorque), $"TorqueOnFlywheelReadout = {flywheelTorque} at step {step}.");
    }

    [Fact]
    public void ClutchLocksOnSlipSignChangeAndGearChangeUnlocks()
    {
        var car = RevTo2000();

        int steps = 0;
        while (!car.IsClutchLocked)
        {
            Assert.True(steps < 120, "Clutch did not lock within 120 steps of the drop.");
            car.Step(Dt, DriveInput);
            steps++;
        }

        // CarClass.cs:268-269: flywheel snaps to the clutch plate, rpm from that speed.
        AssertRelative(car.ClutchAngularVelocity * 60.0 / (2.0 * Math.PI), car.Rpm, 1e-3, "Rpm vs clutch speed");
        // CarClass.cs:455: flywheel follows the rear wheel through 1st gear and the differential.
        AssertRelative(car.RearWheelAngularVelocity * 3.07f * 2.66f, car.FlywheelAngularVelocity, 1e-3, "Flywheel vs rear wheel");

        // CarClass.cs:251-253 / :278: a gear change while locked makes the speeds differ and unlocks.
        car.Step(Dt, DriveInput with { GearUp = true });
        Assert.False(car.IsClutchLocked);
        Assert.Equal(2, car.Gear);
    }
}
