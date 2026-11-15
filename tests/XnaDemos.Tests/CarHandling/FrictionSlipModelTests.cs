using XnaDemos.Demos.CarHandling.Model;

namespace XnaDemos.Tests.CarHandling;

/// <summary>Acceptance 2: the clutch, lateral and longitudinal slip curves (Car.cs:343, 347, 348).</summary>
public class FrictionSlipModelTests
{
    public static TheoryData<string, float, float, float> Curves() => new()
    {
        // name, slip at max, max, baseline (Car.cs:152-154, 130-132, 137-139)
        { "clutch", 20f, 1200f, 900f },
        { "lateral", 30f, 7f, 5f },
        { "longitudinal", 50f, 22f, 15f },
    };

    private static FrictionSlipModel Pick(CarModel car, string name) => name switch
    {
        "clutch" => car.ClutchCurve,
        "lateral" => car.LateralCurve,
        "longitudinal" => car.LongitudinalCurve,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Theory]
    [MemberData(nameof(Curves))]
    public void ZeroAtZeroSlip(string name, float slipAtMax, float max, float baseline)
    {
        _ = slipAtMax; _ = max; _ = baseline;
        var curve = Pick(new CarModel(), name);
        Assert.Equal(0f, curve.Calculate_Slip_Value(0f));
    }

    [Theory]
    [MemberData(nameof(Curves))]
    public void AboutMaxAtTheMaxSlipPoint(string name, float slipAtMax, float max, float baseline)
    {
        _ = baseline;
        var curve = Pick(new CarModel(), name);
        Assert.Equal(slipAtMax, curve.SlipAtMax);
        Assert.Equal(max, curve.Max);
        // 0.5%: the table point at the max-slip index is exactly the max; only float rounding of
        // slip / step moves the interpolation off it.
        float value = curve.Calculate_Slip_Value(slipAtMax);
        Assert.InRange(value, max * 0.995f, max * 1.005f);
        Assert.InRange(curve.Calculate_Slip_Value(-slipAtMax), -max * 1.005f, -max * 0.995f);
    }

    [Theory]
    [MemberData(nameof(Curves))]
    public void ExactlyTheSignedBaselineBeyondTheDecay(string name, float slipAtMax, float max, float baseline)
    {
        _ = slipAtMax; _ = max;
        var curve = Pick(new CarModel(), name);
        Assert.Equal(baseline, curve.Baseline);
        // The table ends at slip DivisionsTotal * SlipStep: clutch 1500 * 20/300 = 100,
        // lateral 12500 * 30/250 = 1500, longitudinal 12500 * 50/250 = 2500.
        float end = curve.DivisionsTotal * curve.SlipStep;
        foreach (float slip in new[] { end * 1.2f, end * 2f, end * 10f })
        {
            Assert.Equal(baseline, curve.Calculate_Slip_Value(slip));
            Assert.Equal(-baseline, curve.Calculate_Slip_Value(-slip));
        }
    }

    [Fact]
    public void BeyondTheDecayAtTheExampleSlips()
    {
        var car = new CarModel();
        Assert.Equal(900f, car.ClutchCurve.Calculate_Slip_Value(200f));
        Assert.Equal(-900f, car.ClutchCurve.Calculate_Slip_Value(-200f));
        Assert.Equal(5f, car.LateralCurve.Calculate_Slip_Value(2000f));
        Assert.Equal(-5f, car.LateralCurve.Calculate_Slip_Value(-2000f));
        Assert.Equal(15f, car.LongitudinalCurve.Calculate_Slip_Value(3000f));
        Assert.Equal(-15f, car.LongitudinalCurve.Calculate_Slip_Value(-3000f));
    }

    [Fact]
    public void HugeAndNaNSlipStayInRange()
    {
        // Port guard: (int) of a huge float saturates, of NaN gives 0 (.NET 9+), so no index throws.
        var curve = new CarModel().LateralCurve;
        Assert.Equal(5f, curve.Calculate_Slip_Value(float.MaxValue));
        Assert.Equal(-5f, curve.Calculate_Slip_Value(float.NegativeInfinity));
        Assert.True(float.IsNaN(curve.Calculate_Slip_Value(float.NaN)));
    }
}
