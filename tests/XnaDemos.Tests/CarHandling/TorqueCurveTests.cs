using XnaDemos.Demos.CarHandling.Model;

namespace XnaDemos.Tests.CarHandling;

/// <summary>Acceptance 1: the engine torque curve as Car.cs:336 builds it.</summary>
public class TorqueCurveTests
{
    // Built exactly as Car.cs:336: (steps 1, 200 Nm at 1000 rpm, 293 Nm peak at 17000, 230 Nm at 19000, PI/4).
    private static TorqueCurve OriginalCurve() =>
        new(1, 200f, 293f, 230f, 1000, 17000, 19000, Math.PI / 4.0);

    [Fact]
    public void EndpointsAndPeakMatchTheOriginalFormula()
    {
        var curve = OriginalCurve();
        // 0.01 Nm (from the plan): at these rpm the formula gives the targets exactly, so only
        // float rounding of the sines separates them; provisional, not measured from a run.
        Assert.InRange(curve.Calculate_Engine_Torque(1000f, true, true), 200f - 0.01f, 200f + 0.01f);
        Assert.InRange(curve.Calculate_Engine_Torque(17000f, true, true), 293f - 0.01f, 293f + 0.01f);
        Assert.InRange(curve.Calculate_Engine_Torque(19000f, true, true), 230f - 0.01f, 230f + 0.01f);
    }

    [Fact]
    public void OutsideTheRangeReturnsZeroWithTheZeroFlags()
    {
        var curve = OriginalCurve();
        Assert.Equal(0f, curve.Calculate_Engine_Torque(999f, true, true));
        Assert.Equal(0f, curve.Calculate_Engine_Torque(19001f, true, true));
        // Without the flags the end values are returned (obj_TorqueCurve.cs:90, 95).
        Assert.Equal(curve.Table[0], curve.Calculate_Engine_Torque(999f, false, false));
        Assert.Equal(curve.Table[curve.NumberTorquePoints - 1], curve.Calculate_Engine_Torque(19001f, false, false));
    }

    [Fact]
    public void PeakIsTheMaximumOfTheTable()
    {
        var curve = OriginalCurve();
        Assert.Equal(18001, curve.NumberTorquePoints);
        float max = curve.Table.Max();
        Assert.InRange(max, 293f - 0.01f, 293f + 0.01f);
    }

    [Fact]
    public void CarModelUsesTheOriginalCurve()
    {
        var car = new CarModel();
        Assert.InRange(car.EngineTorqueCurve.Calculate_Engine_Torque(1000f, true, true), 200f - 0.01f, 200f + 0.01f);
        Assert.InRange(car.EngineTorqueCurve.Calculate_Engine_Torque(17000f, true, true), 293f - 0.01f, 293f + 0.01f);
        Assert.InRange(car.EngineTorqueCurve.Calculate_Engine_Torque(19000f, true, true), 230f - 0.01f, 230f + 0.01f);
    }
}
