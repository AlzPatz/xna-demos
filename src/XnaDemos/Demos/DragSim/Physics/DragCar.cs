namespace XnaDemos.Demos.DragSim.Physics;

/// <summary>
/// The Dodge Viper RT/10 drag car: a line-by-line port of CarClass.cs
/// (legacy/CarSim/DragSimFirstTest/DragSimFirstTest/, April 2009) plus the gear buttons and the
/// on-screen readouts from Game1.cs in the same folder. SI units throughout; clockwise spin
/// (forwards) is positive (CarClass.cs:173).
///
/// The author's known quirks are kept, not fixed; each has a "Quirk" comment citing its legacy line.
/// The original integrates with the real frame time; here the caller passes dt.
///
/// Port guard (the only behaviour change):
/// 1. Torque table index clamp: every TorqueCurve lookup (CarClass.cs:295, :351 and returntorque
///    :612-615) uses Math.Clamp((int)rpm, 0, MaxRpm). The original indexes TorqueCurve[(int)rpm]
///    directly and could go out of range on a negative rpm. Since .NET 9 float-to-int casts saturate
///    and NaN casts to 0, so the clamp always yields a valid index.
/// </summary>
public sealed class DragCar
{
    // WORLD CONSTANTS
    /// <summary>m/s^2. CarClass.cs:13.</summary>
    public const float G = 9.81f;

    // CAR GENERICS
    /// <summary>kg. CarClass.cs:16.</summary>
    public const float CarMass = 1572.0f;
    /// <summary>m (unused by the physics, as in the original). CarClass.cs:17.</summary>
    public const float Length = 4.448f;
    /// <summary>m (unused by the physics, as in the original). CarClass.cs:18.</summary>
    public const float WheelBase = 2.444f;
    /// <summary>Fraction of weight on the front axle. CarClass.cs:19.</summary>
    public const float CentreOfGravity = 0.506f;

    // ENGINE
    /// <summary>Engine braking torque per rpm. CarClass.cs:28.</summary>
    public const float EngineBrakingTorqueFactor = 0.08f;
    /// <summary>CarClass.cs:31.</summary>
    public const int MaxRpm = 6000;
    /// <summary>Nm. CarClass.cs:32.</summary>
    public const float MaxTorque = 644.0f;
    /// <summary>rpm of peak torque. CarClass.cs:33.</summary>
    public const int MaxTorqueRev = 3700;
    /// <summary>Torque at 0 rpm as a fraction of MaxTorque. CarClass.cs:34.</summary>
    public const float TorqueFactorAt0 = 0.6f;
    /// <summary>Torque at MaxRpm as a fraction of MaxTorque. CarClass.cs:35.</summary>
    public const float TorqueFactorAtMaxRpm = 0.35f;

    // FLY WHEEL
    /// <summary>m ("Guess"). CarClass.cs:40.</summary>
    public const float FlywheelRadius = 0.22f;
    /// <summary>kg. CarClass.cs:41.</summary>
    public const float FlywheelMass = 35.0f;

    // DRIVE TRAIN
    /// <summary>CarClass.cs:44.</summary>
    public const float DrivetrainEfficiency = 1.0f;
    /// <summary>CarClass.cs:45.</summary>
    public const int NumGears = 6;

    // CLUTCH
    /// <summary>Nm. CarClass.cs:49.</summary>
    public const float MaxClutchTorque = 2000.0f;
    /// <summary>rad/s; the clutch curve covers slip 0..this. CarClass.cs:51.</summary>
    public const int MaxClutchSlipVelocity = 750;

    // RATIOS
    /// <summary>CarClass.cs:55.</summary>
    public const float DifferentialRatio = 3.07f;
    /// <summary>1st..6th. CarClass.cs:56.</summary>
    private static readonly float[] GearRatios = { 2.66f, 1.78f, 1.3f, 1.00f, 0.74f, 0.5f };

    // AXLE AND WHEELS
    /// <summary>CarClass.cs:60.</summary>
    public const float TireCoefficientOfKineticFriction = 1.7f;
    /// <summary>CarClass.cs:61.</summary>
    public const float TireCoefficientOfStaticFriction = 1.9f;
    /// <summary>Tyre curve covers slip 0..500 percent. CarClass.cs:62.</summary>
    public const int LengthOfTireSlipCurve = 501;
    /// <summary>kg ("Guess"). CarClass.cs:65.</summary>
    public const float AxleMass = 2000.0f;
    /// <summary>kg ("Guess"). CarClass.cs:66.</summary>
    public const float WheelMass = 50.0f;
    /// <summary>m. CarClass.cs:67.</summary>
    public const float WheelRadius = 0.3448f;
    /// <summary>m ("Guess"). CarClass.cs:68.</summary>
    public const float AxleRadius = 0.08f;

    // AERODYNAMICS & DRAG
    /// <summary>m^2. CarClass.cs:82.</summary>
    public const float FrontalArea = 1.91f;
    /// <summary>CarClass.cs:83.</summary>
    public const float DragCoefficient = 0.52f;
    /// <summary>CarClass.cs:84.</summary>
    public const float RollingResistanceFactor = 1.0f;
    /// <summary>Air density, kg/m^3. CarClass.cs:85.</summary>
    public const float Rho = 1.29f;

    // BRAKES
    /// <summary>CarClass.cs:88.</summary>
    public const float BrakeForce = 2000.0f;
    /// <summary>CarClass.cs:89.</summary>
    public const float BrakeFrictionCoefficient = 2.5f;

    // CURVE COEFFICIENTS
    /// <summary>Clutch curve A. CarClass.cs:548.</summary>
    public const float ClutchCurveA = 0.065f;
    /// <summary>Clutch curve B. CarClass.cs:549.</summary>
    public const float ClutchCurveB = 0.0000000007f;
    /// <summary>Clutch curve C. CarClass.cs:550.</summary>
    public const float ClutchCurveC = 0.011f;
    /// <summary>Tyre curve value at slip 0. CarClass.cs:583.</summary>
    public const float TyreCurveZeroFigure = 0.0f;
    /// <summary>Tyre curve A. CarClass.cs:585.</summary>
    public const float TyreCurveA = 1.0f;
    /// <summary>Tyre curve B. CarClass.cs:586.</summary>
    public const float TyreCurveB = 0.005f;
    /// <summary>Brake curve A. CarClass.cs:606.</summary>
    public const float BrakeCurveA = 1.0f;

    // FROM Game1.cs
    /// <summary>Boost factor while boost is held. Game1.cs:98.</summary>
    public const float Boost = 3.0f;
    /// <summary>m/s to mph. Game1.cs:338, :343-344.</summary>
    public const float MphFactor = 2.2369362920544f;
    /// <summary>Wheel radius the rear wheel mph readout uses (not WheelRadius). Game1.cs:338.</summary>
    public const float ReadoutWheelRadius = 0.34f;

    // CURVES AND INERTIAS (CarClass.cs:27, :52, :59, :90, :38, :64)
    private readonly float[] _torqueCurve;
    private readonly float[] _clutchCurve;
    private readonly float[] _longitudinalTireSlipCurve;
    private readonly float[] _brakeSlipCurve;
    private float _flywheelInertia;
    private float _axleAndWheelInertia;

    // STATE (CarClass.cs:22-123)
    private float _xVelocity;
    private float _xAcceleration;
    private float _currentRpm;
    private float _flywheelAngularVelocity;
    private int _currentGear = 1; // CarClass.cs:46
    private float _clutchPlateAngularVelocity;
    private float _frontWheelAngle;
    private float _rearWheelAngle;
    private float _rearWheelAngularVelocity;
    private float _frontWheelAngularVelocity;
    private float _rearWheelAngularAcceleration;
    private float _frontWheelLoad;
    private float _rearWheelLoad;
    private float _frameSecs;

    private float _clutchToFlywheelAngularSlip;
    private float _torqueDeliveredByClutch;
    private float _torqueDeliveredToRearWheels;
    private float _clutchTorqueDirection;
    private float _torqueNetOnWheels;
    private float _rearWheelSlipRatio;
    private float _rearWheelSlipDirection;
    private float _torqueFromWheelFriction;
    private float _forceFromWheelFriction;
    private float _torqueFromRollingResistance;
    private float _torqueFromBraking;
    private float _forceFromAirResistance;

    private float _clutchLastSlipDirection; // CarClass.cs:111
    private bool _boolClutchLock;           // CarClass.cs:112
    private float _torqueFromEngine;

    // Last input, for the readouts Game1.cs prints from its own input variables.
    private float _lastThrottle;
    private float _lastClutch;
    private float _lastBrake;

    /// <summary>CarClass.cs:126-140.</summary>
    public DragCar()
    {
        _torqueCurve = new float[MaxRpm + 1];                          // CarClass.cs:129
        _clutchCurve = new float[MaxClutchSlipVelocity + 1];           // CarClass.cs:130
        _longitudinalTireSlipCurve = new float[LengthOfTireSlipCurve]; // CarClass.cs:131
        _brakeSlipCurve = new float[101];                              // CarClass.cs:132
        CalculateTorqueCurve(_torqueCurve, MaxTorque, MaxTorqueRev, TorqueFactorAt0, TorqueFactorAtMaxRpm, MaxRpm);
        CalculateClutchFrictionalTorqueFactors(_clutchCurve, MaxClutchSlipVelocity);
        CalculateTireSlipRatios(_longitudinalTireSlipCurve);
        CalculateBrakeSlipCurve(_brakeSlipCurve);
        CalculateComponentInertias();
    }

    // ---------------------------------------------------------------- read-only state

    /// <summary>Engine rpm (CarClass.cs:628-629).</summary>
    public float Rpm => _currentRpm;
    /// <summary>Car speed, m/s (xvelocity, CarClass.cs:618-619).</summary>
    public float Speed => _xVelocity;
    /// <summary>Car acceleration, m/s^2 (CarClass.cs:620-621).</summary>
    public float Acceleration => _xAcceleration;
    /// <summary>Current gear, 1..GearCount (CarClass.cs:634-635).</summary>
    public int Gear => _currentGear;
    /// <summary>CarClass.cs:636-637.</summary>
    public int GearCount => NumGears;
    public float FrontWheelAngularVelocity => _frontWheelAngularVelocity;
    /// <summary>CarClass.cs:646-647.</summary>
    public float RearWheelAngularVelocity => _rearWheelAngularVelocity;
    /// <summary>Radians (CarClass.cs:622-623).</summary>
    public float FrontWheelAngle => _frontWheelAngle;
    /// <summary>Radians (CarClass.cs:624-625).</summary>
    public float RearWheelAngle => _rearWheelAngle;
    /// <summary>rad/s. Readout Game1.cs:334 (CarClass.cs:642-643).</summary>
    public float FlywheelAngularVelocity => _flywheelAngularVelocity;
    /// <summary>rad/s. Readout Game1.cs:335 (CarClass.cs:644-645).</summary>
    public float ClutchAngularVelocity => _clutchPlateAngularVelocity;
    /// <summary>Nm. Readout Game1.cs:332 (CarClass.cs:638-639).</summary>
    public float TorqueThroughClutch => _torqueDeliveredByClutch;
    /// <summary>Nm. Readout Game1.cs:333 (CarClass.cs:640-641).</summary>
    public float TorqueToRearWheels => _torqueDeliveredToRearWheels;
    /// <summary>True while the clutch and flywheel turn together (CarClass.cs:112).</summary>
    public bool IsClutchLocked => _boolClutchLock;

    // ---------------------------------------------------------------- readouts (Game1.cs:321-344)

    /// <summary>
    /// Nm, "Max Avaliable Torque": T(rpm) (Game1.cs:323); null ("n/a") when Rpm &gt; MaxRpm
    /// (Game1.cs:321, :328).
    /// </summary>
    public float? MaxAvailableTorque => _currentRpm <= MaxRpm ? TorqueAt((int)_currentRpm) : null;

    /// <summary>
    /// Nm, "Torque On FlyWheel": throttle x T(rpm) - (1 - throttle) x 0.08 x rpm (Game1.cs:324);
    /// null when Rpm &gt; MaxRpm (Game1.cs:329).
    /// Quirk (Game1.cs:324): no +1 and no boost, unlike the physics at CarClass.cs:295, :351.
    /// </summary>
    public float? TorqueOnFlywheelReadout => _currentRpm <= MaxRpm
        ? (_lastThrottle * TorqueAt((int)_currentRpm)) - ((1.0f - _lastThrottle) * EngineBrakingTorqueFactor * _currentRpm)
        : null;

    /// <summary>
    /// mph, "Rear Wheel Rotating Speed" (Game1.cs:338).
    /// Quirk (Game1.cs:338): uses 0.34, not WheelRadius 0.3448.
    /// </summary>
    public float RearWheelSpeedMph => _rearWheelAngularVelocity * ReadoutWheelRadius * MphFactor;

    /// <summary>"Clutch": the engagement value 1 - pressed that the car sees (Game1.cs:340).</summary>
    public float ClutchReadout => _lastClutch;

    /// <summary>"Brake" (Game1.cs:341).</summary>
    public float BrakeReadout => _lastBrake;

    /// <summary>mph, "XSpeed" (Game1.cs:343).</summary>
    public float SpeedMph => _xVelocity * MphFactor;

    /// <summary>mph/s, "XAcceleration" (Game1.cs:344).</summary>
    public float AccelerationMph => _xAcceleration * MphFactor;

    // ---------------------------------------------------------------- lookups

    /// <summary>
    /// Engine torque at <paramref name="rpm"/>, Nm. Port of returntorque (CarClass.cs:612-615) with
    /// port guard 1: the index is clamped to 0..MaxRpm.
    /// </summary>
    public float TorqueAt(int rpm) => _torqueCurve[Math.Clamp(rpm, 0, MaxRpm)];

    /// <summary>Clutch curve factor (0..~2.5 of MaxClutchTorque) at integer slip 0..750 rad/s (CarClass.cs:554-558).</summary>
    public float ClutchFactorAt(int slip) => _clutchCurve[slip];

    // ---------------------------------------------------------------- step

    /// <summary>
    /// One update: the gear buttons (Game1.cs:195-211, applied before the car update as in
    /// Game1.cs:167-169) then UpdateCarState (CarClass.cs:152-161).
    /// </summary>
    public void Step(float dt, DragInput input)
    {
        // Game1.cs:200: up if below the top gear; Game1.cs:208: down if above 1st.
        if (input.GearUp && _currentGear < NumGears) _currentGear++;
        if (input.GearDown && _currentGear > 1) _currentGear--;

        float throttle = input.Throttle;
        float clutch = 1.0f - input.Clutch; // engagement, Game1.cs:186-190
        float brake = input.Brake;
        float boost = input.Boost ? Boost : 1.0f; // Game1.cs:178-179

        _lastThrottle = throttle;
        _lastClutch = clutch;
        _lastBrake = brake;

        _frameSecs = dt; // CarClass.cs:155
        CalculateWeightDistribution();
        CalculateEngineAndDriveTrainTorque(throttle, clutch, brake, boost);
    }

    private void CalculateComponentInertias()
    {
        // CarClass.cs:145: solid cylinder (m x r^2) / 2
        _flywheelInertia = (FlywheelMass * (FlywheelRadius * FlywheelRadius)) / 2.0f;
        // CarClass.cs:147: two wheels and the axle
        _axleAndWheelInertia = (2.0f * ((WheelMass * (WheelRadius * WheelRadius)) / 2.0f)) + ((AxleMass * (AxleRadius * AxleRadius)) / 2.0f);
    }

    private void CalculateWeightDistribution()
    {
        // CarClass.cs:166-167: no acceleration effects
        _frontWheelLoad = CarMass * CentreOfGravity * G;
        _rearWheelLoad = CarMass * (1.0f - CentreOfGravity) * G;
    }

    private void CalculateEngineAndDriveTrainTorque(float throttle, float clutch, float brake, float boost)
    {
        // WORK OUT TYRE FORCES (CarClass.cs:196-199)
        _rearWheelSlipRatio = (100.0f) * (float)(((_rearWheelAngularVelocity * WheelRadius) - _xVelocity) / (Math.Abs(_xVelocity) + 1.0f));

        // CarClass.cs:204-205
        if (_rearWheelSlipRatio > 0.0f) _rearWheelSlipDirection = 1.0f;
        else _rearWheelSlipDirection = -1.0f;

        int tempInt1;
        int tempInt2;

        // BRAKES (CarClass.cs:209-225)
        if (Math.Abs((double)_rearWheelAngularVelocity) > 99.0)
        {
            _torqueFromBraking = -(_rearWheelAngularVelocity / ((float)(Math.Abs((double)_rearWheelAngularVelocity))))
                                    * brake * BrakeForce * BrakeFrictionCoefficient * _brakeSlipCurve[100];
        }
        else
        {
            if ((Math.Abs((double)_rearWheelAngularVelocity)) > 0.0f)
            {
                tempInt1 = (int)(Math.Abs((double)_rearWheelAngularVelocity));
                tempInt2 = (int)(Math.Abs((double)_rearWheelAngularVelocity)) + 1;
                // Quirk (CarClass.cs:222): interpolates with the signed wheel speed, so a wheel turning
                // backwards reads off the wrong side of the brake curve.
                _torqueFromBraking = -(_rearWheelAngularVelocity / ((float)(Math.Abs((double)_rearWheelAngularVelocity))))
                                        * brake * BrakeForce * BrakeFrictionCoefficient
                                        * (_brakeSlipCurve[tempInt1] + ((_rearWheelAngularVelocity - tempInt1) * (_brakeSlipCurve[tempInt2] - _brakeSlipCurve[tempInt1])));
            }
            else _torqueFromBraking = 0.0f; // CarClass.cs:224: no brakes if stationary
        }

        // CarClass.cs:228: very simple rolling resistance
        _torqueFromRollingResistance = (float)((-1.0f) * (RollingResistanceFactor * WheelRadius * _xVelocity));

        // WORK OUT ENGINE FORCES
        // CarClass.cs:236: clutch plate speed back through the gearbox and differential. Must stay the
        // same expression as the catch-up at CarClass.cs:455 so slip is exactly 0 while locked.
        _clutchPlateAngularVelocity = _rearWheelAngularVelocity * (DifferentialRatio * GearRatios[_currentGear - 1]);

        // CarClass.cs:239-241
        _clutchToFlywheelAngularSlip = _flywheelAngularVelocity - _clutchPlateAngularVelocity;
        if (_clutchToFlywheelAngularSlip >= 0.0f) _clutchTorqueDirection = 1.0f;
        else _clutchTorqueDirection = -1.0f;

        // CHECKING FOR CLUTCH LOCK (CarClass.cs:247-279)
        if (((_clutchLastSlipDirection != 0.0f) && (_clutchLastSlipDirection != _clutchTorqueDirection) && (clutch == 1.0f))
                || ((_clutchToFlywheelAngularSlip == 0.0f) && (clutch == 1.0f)))
        {
            // CarClass.cs:251-253: already locked and speeds differ, must be a gear change
            if ((_clutchToFlywheelAngularSlip != 0.0f) && (_boolClutchLock))
            {
                _boolClutchLock = false;
            }
            else
            {
                _boolClutchLock = true;

                // CarClass.cs:268 "CHEAT!!": the flywheel jumps to the clutch speed (no conservation
                // of angular momentum).
                _flywheelAngularVelocity = _clutchPlateAngularVelocity;
                _currentRpm = (60.0f * _flywheelAngularVelocity) / ((float)(2.0f * Math.PI)); // CarClass.cs:269

                // Quirk (CarClass.cs:272): rpm is clamped to 0 but the flywheel speed is left negative.
                if (_currentRpm < 0.0f) _currentRpm = 0.0f;
            }
        }
        else
        {
            _boolClutchLock = false; // CarClass.cs:278
        }

        _clutchLastSlipDirection = _clutchTorqueDirection; // CarClass.cs:282

        if (_boolClutchLock)
        {
            // Non-slipping clutch (CarClass.cs:286-303)
            if (_currentRpm <= MaxRpm)
            {
                // CarClass.cs:295-296; port guard 1 clamps the index (see class comment).
                _torqueFromEngine = (((throttle * ((boost * _torqueCurve[Math.Clamp((int)_currentRpm, 0, MaxRpm)]) + ((EngineBrakingTorqueFactor * _currentRpm) + 1)))
                                    - ((EngineBrakingTorqueFactor * _currentRpm) + 1)));
            }
            else
                // Quirk (CarClass.cs:299): engine braking above maxrpm is -0.08 x rpm + 1, not -(0.08 x rpm + 1).
                _torqueFromEngine = ((((-EngineBrakingTorqueFactor * _currentRpm) + 1)));

            _torqueDeliveredToRearWheels = _torqueFromEngine * GearRatios[_currentGear - 1] * DifferentialRatio * DrivetrainEfficiency; // CarClass.cs:301
            _torqueDeliveredByClutch = _torqueFromEngine; // CarClass.cs:302: for the label
        }
        else
        {
            // Slipping clutch (CarClass.cs:304-365)
            tempInt1 = (int)(_clutchTorqueDirection * _clutchToFlywheelAngularSlip);
            // Quirk (CarClass.cs:314): for negative slip this is |slip| - 1, one point below tempInt1
            // instead of above, so the interpolation reads the wrong way.
            tempInt2 = (int)(_clutchTorqueDirection * (_clutchToFlywheelAngularSlip + 1.0f));

            if ((_clutchTorqueDirection * _clutchToFlywheelAngularSlip) > (MaxClutchSlipVelocity - 1.0f))
            {
                // CarClass.cs:321: past the end of the curve use the last value
                _torqueDeliveredByClutch = clutch * _clutchTorqueDirection * MaxClutchTorque * _clutchCurve[MaxClutchSlipVelocity];
            }
            else
            {
                // CarClass.cs:328-330: interpolate the clutch curve
                _torqueDeliveredByClutch = clutch * _clutchTorqueDirection * MaxClutchTorque
                                            * (_clutchCurve[tempInt1] + (((_clutchTorqueDirection * _clutchToFlywheelAngularSlip) - tempInt1)
                                                                        * (_clutchCurve[tempInt2] - _clutchCurve[tempInt1])));
            }

            // CarClass.cs:339: drivetrain inertia ignored
            _torqueDeliveredToRearWheels = _torqueDeliveredByClutch * GearRatios[_currentGear - 1] * DifferentialRatio * DrivetrainEfficiency;

            if (_currentRpm <= MaxRpm)
            {
                // CarClass.cs:351-352; port guard 1 clamps the index (see class comment).
                _flywheelAngularVelocity += (((throttle * ((boost * _torqueCurve[Math.Clamp((int)_currentRpm, 0, MaxRpm)]) + ((EngineBrakingTorqueFactor * _currentRpm) + 1)))
                                    - ((EngineBrakingTorqueFactor * _currentRpm) + 1) - (_torqueDeliveredByClutch)) / _flywheelInertia) * _frameSecs;
            }
            else
                // Quirk (CarClass.cs:355): engine braking above maxrpm is -0.08 x rpm + 1, not -(0.08 x rpm + 1).
                _flywheelAngularVelocity += ((((-EngineBrakingTorqueFactor * _currentRpm) + 1) - (_torqueDeliveredByClutch))
                                                / _flywheelInertia) * _frameSecs;

            // CarClass.cs:359
            if (_flywheelAngularVelocity < 0.0f) _flywheelAngularVelocity = 0.0f;

            // CarClass.cs:362
            _currentRpm = (60.0f * _flywheelAngularVelocity) / ((float)(2.0f * Math.PI));
        }

        // Quirk (CarClass.cs:384-391, the author's own notes): "WHEN SLOWDOWN ON ITS OWN, REAR WHEEL
        // SPINS ON ITS OWN (SOMETHING WRONG WITH FORCE DIRECTION I THINK) AND IT EVENTUALLY GOES INTO
        // REVERSE" and "AHH ALSO NEED TO CHECK THIS ALL FOR SIGN ISSUES!". Coasting wheelspin and
        // creeping into reverse are kept; they come from the sign quirks noted at :222, :399-416, :435.

        // CALCULATING TIRE FORCE (CarClass.cs:396-441)
        if (_rearWheelSlipRatio == 0.0)
        {
            // CarClass.cs:398 printed Debug.WriteLine("GOTHERE") here; dropped.

            // Quirk (CarClass.cs:399-416): compares a force (torque / r) with the friction limit, then
            // stores a force-sized value (load x mu) as a torque in the else branch, and the road force
            // below is torque / r with that torque negative. A launch from rest (slip ratio exactly 0)
            // therefore pushes the car backwards for one step.
            if ((_torqueDeliveredToRearWheels / WheelRadius) <= (_rearWheelLoad * TireCoefficientOfStaticFriction))
            {
                _torqueFromWheelFriction = -_torqueDeliveredToRearWheels;
            }
            else
            {
                if ((_torqueDeliveredToRearWheels + _torqueFromRollingResistance + _torqueFromBraking) >= 0.0)
                {
                    _torqueFromWheelFriction = -(_rearWheelLoad * TireCoefficientOfStaticFriction);
                }
                else
                {
                    _torqueFromWheelFriction = +(_rearWheelLoad * TireCoefficientOfStaticFriction);
                }
            }

            _forceFromWheelFriction = _torqueFromWheelFriction / WheelRadius; // CarClass.cs:416
        }
        else
        {
            // TIRE SLIPPING VERSION (CarClass.cs:423-438)
            if (((int)(Math.Abs((double)_rearWheelSlipRatio))) > (LengthOfTireSlipCurve - 2))
            {
                _forceFromWheelFriction = _rearWheelSlipDirection * _rearWheelLoad * TireCoefficientOfKineticFriction * _longitudinalTireSlipCurve[LengthOfTireSlipCurve - 1];
            }
            else
            {
                tempInt1 = (int)(Math.Abs((double)_rearWheelSlipRatio));
                tempInt2 = (int)(Math.Abs((double)_rearWheelSlipRatio)) + 1;

                // Quirk (CarClass.cs:435): interpolates with the signed slip ratio, so negative slip reads
                // off the wrong side of the tyre curve (small negative slips give a forward force).
                _forceFromWheelFriction = _rearWheelSlipDirection * _rearWheelLoad * TireCoefficientOfKineticFriction
                                            * (_longitudinalTireSlipCurve[tempInt1] + ((_rearWheelSlipRatio - tempInt1) * (_longitudinalTireSlipCurve[tempInt2] - _longitudinalTireSlipCurve[tempInt1])));
            }

            _torqueFromWheelFriction = -_forceFromWheelFriction * WheelRadius; // CarClass.cs:438
        }

        // FINAL TORQUE ON WHEEL (CarClass.cs:444-451)
        _torqueNetOnWheels = _torqueDeliveredToRearWheels + _torqueFromWheelFriction + _torqueFromRollingResistance + _torqueFromBraking;
        _rearWheelAngularAcceleration = (_torqueNetOnWheels / (_axleAndWheelInertia));
        _rearWheelAngularVelocity += _rearWheelAngularAcceleration * _frameSecs;

        // CarClass.cs:455: if locked the flywheel catches up.
        // Quirk (CarClass.cs:448, :455): the wheel accelerates with the wheel and axle inertia only (the
        // locked flywheel's inertia is ignored), and rpm is not refreshed here; it is refreshed at the
        // start of the next step by the lock branch (CarClass.cs:269).
        if (_boolClutchLock) _flywheelAngularVelocity = _rearWheelAngularVelocity * (DifferentialRatio * GearRatios[_currentGear - 1]);

        _rearWheelAngle += _rearWheelAngularVelocity * _frameSecs; // CarClass.cs:457

        // CarClass.cs:460-461: front wheel just rolls at car speed
        _frontWheelAngularVelocity = _xVelocity / WheelRadius;
        _frontWheelAngle += _frontWheelAngularVelocity * _frameSecs;

        // CarClass.cs:463-489: the do/while wraps as plain while loops (same behaviour).
        // Quirk (CarClass.cs:466, :480): angles wrap only above 2 x pi; negative angles never wrap.
        while (_rearWheelAngle > ((float)(2.0 * Math.PI)))
        {
            _rearWheelAngle -= ((float)(2.0 * Math.PI));
        }
        while (_frontWheelAngle > ((float)(2.0 * Math.PI)))
        {
            _frontWheelAngle -= ((float)(2.0 * Math.PI));
        }

        // Car acceleration (CarClass.cs:493-495)
        _forceFromAirResistance = 0.5f * DragCoefficient * FrontalArea * _xVelocity * (float)(Math.Abs((double)(_xVelocity))) * Rho;
        _xAcceleration = (_forceFromWheelFriction - (RollingResistanceFactor * _xVelocity) - _forceFromAirResistance) / CarMass;
        _xVelocity += _xAcceleration * _frameSecs;
    }

    // ---------------------------------------------------------------- curve tables

    private static void CalculateTorqueCurve(float[] curve, float maxT, int maxTRev, float tAt0, float tAtMax, int maxrpm)
    {
        // CarClass.cs:503-530: two 1 - x^2 curves, rising from tAt0 x maxT at 0 rpm to maxT at maxTRev,
        // then falling to tAtMax x maxT at maxrpm.
        float powerfactoratzero = (float)Math.Sqrt((double)(1.0 - tAt0));
        float powerfactoratmax = (float)Math.Sqrt((double)(1.0 - tAtMax));

        for (int i = 0; i < maxrpm + 1; i++)
        {
            if (i < maxTRev)
            {
                curve[i] = maxT * (1.0f - ((powerfactoratzero * (((1.0f * maxTRev) - (1.0f * i)) / (1.0f * maxTRev))) * (powerfactoratzero * (((1.0f * maxTRev) - (1.0f * i)) / ((1.0f * maxTRev))))));
            }
            else if (i > maxTRev)
            {
                curve[i] = maxT * (1.0f - ((powerfactoratmax * (((1.0f * i) - (1.0f * maxTRev)) / ((1.0f * maxrpm) - (1.0f * maxTRev)))) * (powerfactoratmax * (((1.0f * i) - (1.0f * maxTRev)) / ((1.0f * maxrpm) - (1.0f * maxTRev))))));
            }
            else
            {
                curve[i] = maxT; // CarClass.cs:527
            }
        }
    }

    private static void CalculateClutchFrictionalTorqueFactors(float[] curve, int maxslipv)
    {
        // CarClass.cs:532-559: 1 - e^(-A x s) + B x s^2 x e^(C x s)
        float a = ClutchCurveA;
        float b = ClutchCurveB;
        float c = ClutchCurveC;

        for (int i = 0; i < (maxslipv + 1); i++)
        {
            curve[i] = (float)(1.0f - (float)(Math.Exp((double)(-1.0f * a * i))) + ((b * (1.0f * i * i)) * (Math.Exp((double)(c * 1.0 * i)))));
        }
    }

    private static void CalculateTireSlipRatios(float[] curve)
    {
        // CarClass.cs:561-602: slip 0..500 percent; (1 - e^(-A x s / 5)) - s x B / 5
        float zerofigure = TyreCurveZeroFigure;
        float a = TyreCurveA;
        float b = TyreCurveB;

        for (int i = 0; i < (501); i++) // CarClass.cs:591 (literal 501 in the original)
        {
            if (i == 0) curve[i] = zerofigure;
            else
            {
                curve[i] = (float)((1 - Math.Exp((double)(a * -1.0 * i / 5.0))) - (1.0 * i * b / 5.0));
            }
        }
    }

    private static void CalculateBrakeSlipCurve(float[] curve)
    {
        // CarClass.cs:604-610
        float a = BrakeCurveA;

        for (int i = 0; i < 101; i++) curve[i] = 1.0f - (float)(Math.Exp((double)(-a * 1.0 * i)));
    }
}
