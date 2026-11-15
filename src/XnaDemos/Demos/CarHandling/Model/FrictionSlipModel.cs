namespace XnaDemos.Demos.CarHandling.Model;

/// <summary>
/// Friction against slip velocity (clutch torque, tyre grip, brake force): a line-by-line port of
/// obj_FrictionSlipModel.cs
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Car/obj_FrictionSlipModel.cs).
/// The table rises exponentially from 0 to the max at the max-slip point (lines 35-40), decays
/// along a sine to the baseline over (multiple - 1) more spans (lines 42-48), and the lookup
/// returns the signed baseline beyond the table (lines 74-79).
///
/// Port guard (no behaviour change): obj_FrictionSlipModel.cs:71-72 cast the float table position
/// to int. Since .NET 9 a float-to-int cast of a huge value saturates (int.MaxValue, so the
/// "beyond the table" branch is taken) and NaN casts to 0 (so index 0 and 1 are read), so the
/// index always stays in range.
/// </summary>
public sealed class FrictionSlipModel
{
    /// <summary>obj_FrictionSlipModel.cs:10.</summary>
    public float SlipAtMax { get; }
    /// <summary>Slip per table entry. obj_FrictionSlipModel.cs:11.</summary>
    public float SlipStep { get; }
    /// <summary>obj_FrictionSlipModel.cs:13.</summary>
    public int SlipMultipleAtBaseline { get; }
    /// <summary>obj_FrictionSlipModel.cs:15.</summary>
    public float Max { get; }
    /// <summary>obj_FrictionSlipModel.cs:16.</summary>
    public float Baseline { get; }
    /// <summary>obj_FrictionSlipModel.cs:18.</summary>
    public int DivisionsToMax { get; }
    /// <summary>obj_FrictionSlipModel.cs:19.</summary>
    public int DivisionsTotal { get; }

    private readonly float[] _curve; // obj_FrictionSlipModel.cs:21

    /// <summary>The tabulated curve. obj_FrictionSlipModel.cs:21.</summary>
    public IReadOnlyList<float> Table => _curve;

    /// <summary>obj_FrictionSlipModel.cs:23-58.</summary>
    public FrictionSlipModel(float maxTorque, float baselineTorque, float slipAtMaxTorque, int slipMultipleAtBaselineTorque, int numberDivisionsToMaxTorque)
    {
        SlipAtMax = slipAtMaxTorque;
        SlipMultipleAtBaseline = slipMultipleAtBaselineTorque;
        Max = maxTorque;
        Baseline = baselineTorque;
        DivisionsToMax = numberDivisionsToMaxTorque;
        DivisionsTotal = DivisionsToMax * SlipMultipleAtBaseline;

        _curve = new float[DivisionsTotal];

        // Calculation of torque up until maximum torque (obj_FrictionSlipModel.cs:35-40)
        float stepEx = 1.0f / (1.0f * DivisionsToMax);
        for (int i = 0; i < DivisionsToMax; i++)
        {
            float scaledValue = ((float)Math.Exp((double)(i * stepEx)) - 1.0f) / ((float)Math.Exp(1.0) - 1.0f);
            _curve[i] = Max * scaledValue;
        }

        // Sine decay to the baseline (obj_FrictionSlipModel.cs:42-48)
        int divisionsInDecay = DivisionsTotal - DivisionsToMax;
        float stepDecay = ((float)Math.PI / 2.0f) / (1.0f * divisionsInDecay);
        for (int j = DivisionsToMax; j < DivisionsTotal; j++)
        {
            float scaledValue = 1.0f - (float)Math.Sin((j - DivisionsToMax) * stepDecay);
            _curve[j] = Baseline + (scaledValue * (Max - Baseline));
        }

        SlipStep = SlipAtMax / (1.0f * DivisionsToMax); // obj_FrictionSlipModel.cs:50
    }

    /// <summary>
    /// Friction for a slip velocity; odd in sign. obj_FrictionSlipModel.cs:60-86.
    /// </summary>
    public float Calculate_Slip_Value(float slipVelocity)
    {
        bool negativeSlip;
        if (slipVelocity >= 0.0f) negativeSlip = false;
        else negativeSlip = true;

        float slipToUse;
        if (negativeSlip) slipToUse = slipVelocity * -1.0f;
        else slipToUse = slipVelocity;

        float arrayPoint = slipToUse / SlipStep;
        int minPoint = (int)arrayPoint; // see the port guard note on the class
        int maxPoint = (int)arrayPoint + 1;

        if (minPoint > DivisionsTotal - 2)
        {
            if (negativeSlip)
                return -Baseline;
            else return Baseline;
        }
        else
        {
            if (negativeSlip)
                return -(_curve[minPoint] + ((_curve[maxPoint] - _curve[minPoint]) * (arrayPoint - minPoint)));
            else return _curve[minPoint] + ((_curve[maxPoint] - _curve[minPoint]) * (arrayPoint - minPoint));
        }
    }
}
