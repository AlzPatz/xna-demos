namespace XnaDemos.Demos.CarHandling.Model;

/// <summary>
/// Engine torque curve: a line-by-line port of obj_TorqueCurve.cs
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Car/obj_TorqueCurve.cs).
/// Two partial sine segments, min rpm to peak-torque rpm and peak-torque rpm to max rpm, tabulated
/// every RpmStep rpm and read back with linear interpolation. The int, float and double casts are
/// the original's.
///
/// Port guard (no behaviour change): obj_TorqueCurve.cs:100 casts the float index to int. Since
/// .NET 9 a float-to-int cast saturates and NaN casts to 0, and the range checks at :87 and :92
/// already keep finite rpm inside the table, so the index always stays in range.
/// </summary>
public sealed class TorqueCurve
{
    /// <summary>obj_TorqueCurve.cs:10.</summary>
    public int RpmStep { get; }
    /// <summary>obj_TorqueCurve.cs:11.</summary>
    public int RpmRange { get; }
    /// <summary>obj_TorqueCurve.cs:13.</summary>
    public int RpmMin { get; }
    /// <summary>obj_TorqueCurve.cs:14.</summary>
    public int RpmMax { get; }
    /// <summary>obj_TorqueCurve.cs:16.</summary>
    public int NumberTorquePoints { get; }

    private readonly float[] _torqueCurve; // obj_TorqueCurve.cs:18

    /// <summary>The tabulated torque, Nm, one entry per RpmStep from RpmMin. obj_TorqueCurve.cs:18.</summary>
    public IReadOnlyList<float> Table => _torqueCurve;

    /// <summary>obj_TorqueCurve.cs:21-82.</summary>
    public TorqueCurve(int rpmStep, float torqueAtMinRpm, float maxTorque, float torqueAtMaxRpm,
                       int minRpm, int maxTorqueRpm, int maxRpm, double radianAngleAtMinRpm)
    {
        RpmStep = rpmStep;
        RpmRange = maxRpm - minRpm;
        RpmMin = minRpm;
        RpmMax = maxRpm;

        NumberTorquePoints = (RpmRange / RpmStep) + 1;

        int firstRpmRange = maxTorqueRpm - minRpm;
        int secondRpmRange = maxRpm - maxTorqueRpm;

        _torqueCurve = new float[NumberTorquePoints];

        double rads = (Math.PI / 2.0) - radianAngleAtMinRpm;
        double radStep = rads / (1.0 * (firstRpmRange / RpmStep));

        float minFactor = (float)Math.Sin(radianAngleAtMinRpm);
        float maxFactor = 1.0f;
        float diffFactor = maxFactor - minFactor;

        float torqueChange = maxTorque - torqueAtMinRpm;

        float torqueScaler = torqueChange / diffFactor;

        float baseTorque = torqueAtMinRpm - ((torqueScaler) * (float)Math.Sin(radianAngleAtMinRpm));

        // Set up the first half of the torque curve (obj_TorqueCurve.cs:52-55)
        for (int i = 0; i < (firstRpmRange / RpmStep); i++)
        {
            _torqueCurve[i] = baseTorque + ((torqueScaler) * ((float)Math.Sin((double)(radianAngleAtMinRpm + (i * radStep)))));
        }

        radStep = rads / (1.0 * (secondRpmRange / RpmStep));

        torqueChange = maxTorque - torqueAtMaxRpm;
        torqueScaler = torqueChange / diffFactor;

        baseTorque = torqueAtMaxRpm - ((torqueScaler) * (float)Math.Sin(radianAngleAtMinRpm));

        // Set up second half of the torque curve (obj_TorqueCurve.cs:65-68)
        for (int i = firstRpmRange / RpmStep; i < (RpmRange / RpmStep) + 1; i++)
        {
            _torqueCurve[i] = baseTorque + ((torqueScaler) * (float)Math.Sin((Math.PI / 2.0) - ((i - (firstRpmRange / RpmStep)) * radStep)));
        }
    }

    /// <summary>
    /// Torque, Nm, at an rpm by linear interpolation between the tabulated points.
    /// obj_TorqueCurve.cs:85-108.
    /// </summary>
    public float Calculate_Engine_Torque(float rpm, bool returnZeroBelowMinRpm, bool returnZeroAboveMaxRpm)
    {
        if (rpm < (1.0f * RpmMin))
        {
            if (returnZeroBelowMinRpm) return 0.0f;
            else return _torqueCurve[0];
        }
        else if (rpm > (1.0f * RpmMax))
        {
            if (returnZeroAboveMaxRpm) return 0.0f;
            else return _torqueCurve[NumberTorquePoints - 1];
        }
        else
        {
            float fIndex = ((rpm - RpmMin) / (1.0f * (RpmMax - RpmMin))) * (1.0f * (NumberTorquePoints - 1));
            int indexLow = (int)fIndex; // truncates; see the port guard note on the class
            if (indexLow == NumberTorquePoints - 1) return _torqueCurve[NumberTorquePoints - 1];
            else
            {
                int indexHigh = indexLow + 1;
                return _torqueCurve[indexLow] + ((fIndex - (float)indexLow) * (_torqueCurve[indexHigh] - _torqueCurve[indexLow]));
            }
        }
    }
}
