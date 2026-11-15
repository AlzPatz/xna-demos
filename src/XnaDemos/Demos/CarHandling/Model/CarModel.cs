using System.Numerics;

namespace XnaDemos.Demos.CarHandling.Model;

/// <summary>Gearbox type (Car.cs:21, Transmission_Type MT / AT).</summary>
public enum CarTransmission
{
    /// <summary>MT: ShiftUp / ShiftDown change gear (Car.cs:269-289).</summary>
    Manual,
    /// <summary>AT: shifts on rpm (Car.cs:291-315).</summary>
    Automatic,
}

/// <summary>
/// The top-down F1 car: a port of Car.cs
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Car/Car.cs: UpdateControls,
/// InitialiseCar, UpdateCarPhysics, CalculateSpeed) with no physics engine, no Config globals and
/// no drawing. Config values are cited as Config.cs:N
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Config.cs) and screen set-up as
/// Game1.cs:N (same folder). Only the FR drive type exists in the original (Car.cs:24), so only
/// its branches are ported.
///
/// Each Step reads the body the physics world reports and returns the four wheel impulses
/// (FL, FR, RL, RR) at their world points, plus CentreImpulse (air drag and the reverse push,
/// which the original applies at the centre of mass). The host must apply all five.
///
/// Farseer's ApplyLinearImpulse changes the body's velocity at once, and later reads in the same
/// update (Car.cs:531, 546, 587, 903) see the change. Step keeps a working copy of the linear and
/// angular velocity seeded from the BodyState and applies each impulse to it as it is produced,
/// using Mass and Inertia (the 0.95-scaled box Farseer built at Car.cs:186-187), so those reads
/// match.
///
/// The author's quirks are kept, not fixed; each has a "Quirk" comment citing its legacy line.
/// Dropped: f_direction_wheel (Car.cs:774, 814; unused, and NaN at 0 rad/s) and the diagnostics
/// HUD message (Car.cs:897).
/// </summary>
public sealed class CarModel
{
    // WORLD
    /// <summary>m/s^2. Car.cs:28.</summary>
    public const float G = 9.81f;

    /// <summary>The longest physics step, s: world.Step(Math.Min(dt, 1/30)). Game1.cs:306.</summary>
    public const float MaxStep = 1f / 30f;

    // DIMENSIONS
    /// <summary>kg. Car.cs:48.</summary>
    public const float CarMass = 620.0f;
    /// <summary>m. Car.cs:49.</summary>
    public const float CoGHeight = 0.05f;
    /// <summary>Fraction of weight on the rear axle. Car.cs:50.</summary>
    public const float MassDistributionRear = 0.5f;

    // ENGINE
    /// <summary>Initial rpm. Car.cs:55.</summary>
    public const float EngineRpmStart = 1000.0f;
    /// <summary>Car.cs:56 (an int in the original).</summary>
    public const int EngineRpmMin = 1000;
    /// <summary>Car.cs:57.</summary>
    public const float EngineRpmMax = 19000;
    /// <summary>rpm of peak torque. Car.cs:58.</summary>
    public const int EngineRpmMaxTorque = 17000;
    /// <summary>Nm. Car.cs:59.</summary>
    public const float EngineTorqueMax = 293;
    /// <summary>Nm. Car.cs:60.</summary>
    public const float EngineTorqueAtMaxRpm = 230;
    /// <summary>Nm. Car.cs:61.</summary>
    public const float EngineTorqueAtMinRpm = 200;
    /// <summary>Shape of the torque curve. Car.cs:62.</summary>
    public const double TorqueCurveAngleAtMinRpm = Math.PI / 4.0;
    /// <summary>rpm between torque table points. Car.cs:63.</summary>
    public const int TorqueCurveSteps = 1;
    /// <summary>Engine rolling resistance torque per rpm with no throttle. Car.cs:66.</summary>
    public const float EngineRollResistTorqueFactor = 0.05f;
    /// <summary>Initial value of f_ENGINE_RollingResistance (overwritten before use). Car.cs:163.</summary>
    public const float EngineRollingResistanceStart = 0.01f;

    // FLYWHEEL
    /// <summary>kg. Car.cs:70.</summary>
    public const float FlywheelMass = 18.0f;
    /// <summary>m. Car.cs:72.</summary>
    public const float FlywheelRadius = 0.15f;
    /// <summary>rad/s. Car.cs:74.</summary>
    public const float FlywheelAngularVelocityStart = 0.0f;

    // STEERING
    /// <summary>rad (MathHelper.Pi * 0.125f). Car.cs:78.</summary>
    public const float SteerMaxAngle = MathF.PI * 0.125f;

    // TRANSMISSION
    /// <summary>Car.cs:82.</summary>
    public const int NumGears = 7;
    /// <summary>1st..7th. Car.cs:83.</summary>
    private static readonly float[] GearRatios = { 3.23f, 2.19f, 1.71f, 1.39f, 1.16f, 0.93f, 0.80f };
    /// <summary>Car.cs:84.</summary>
    public const float DifferentialRatio = 7.36f;
    /// <summary>Automatic upshift above this fraction of max rpm. Car.cs:292.</summary>
    public const float AutoUpshiftRpmFraction = 0.95f;
    /// <summary>Automatic downshift below this rpm (f_GEARS_LowerRPMChangeLimit). Config.cs:19.</summary>
    public const float GearsLowerRpmChangeLimit = 14000.0f;

    /// <summary>kg. Car.cs:86.</summary>
    public const float DrivetrainMass = 80.0f;
    /// <summary>m. Car.cs:87.</summary>
    public const float DrivetrainIdealisedRadius = 0.33f;

    // WHEELS
    /// <summary>m, FL FR RL RR. Car.cs:94.</summary>
    private static readonly float[] WheelRadius = { 0.33f, 0.33f, 0.33f, 0.33f };
    /// <summary>kg, FL FR RL RR. Car.cs:96.</summary>
    private static readonly float[] WheelMass = { 15.0f, 15.0f, 20.0f, 20.0f };

    // TYRES (the commented-out alternatives at Car.cs:114-126 are not used)
    /// <summary>Car.cs:130.</summary>
    public const float MaxTyreForceLat = 7.0f;
    /// <summary>Car.cs:131.</summary>
    public const float BaseTyreForceLat = 5.0f;
    /// <summary>Car.cs:132.</summary>
    public const float TyreSlipMaxForceLat = 30.0f;
    /// <summary>Car.cs:133.</summary>
    public const int LatTyreSlipMultiBaselineForce = 50;
    /// <summary>Car.cs:134.</summary>
    public const int LatTyreSlipDivsToMax = 250;

    /// <summary>Car.cs:137.</summary>
    public const float MaxTyreForceLon = 22.0f;
    /// <summary>Car.cs:138.</summary>
    public const float BaseTyreForceLon = 15.0f;
    /// <summary>Car.cs:139.</summary>
    public const float TyreSlipMaxForceLon = 50.0f;
    /// <summary>Car.cs:140.</summary>
    public const int LonTyreSlipMultiBaselineForce = 50;
    /// <summary>Car.cs:141.</summary>
    public const int LonTyreSlipDivsToMax = 250;

    // BRAKES
    /// <summary>Car.cs:144.</summary>
    public const float BrakeBiasRear = 0.5f;
    /// <summary>Car.cs:146.</summary>
    public const float MaxBrakeForce = 10000.0f;
    /// <summary>Car.cs:147.</summary>
    public const float BaseBrakeForce = 8000.0f;
    /// <summary>Car.cs:148.</summary>
    public const float BrakeSlipMaxForce = 10.0f;
    /// <summary>Car.cs:149.</summary>
    public const int BrakeSlipMultiBaselineForce = 10;
    /// <summary>Car.cs:150.</summary>
    public const int BrakeSlipDivsToMax = 250;
    /// <summary>Car.cs:151.</summary>
    public const float BrakeBaseForce = 500.0f;

    // CLUTCH
    /// <summary>Nm. Car.cs:152.</summary>
    public const float ClutchTorqueMax = 1200.0f;
    /// <summary>Nm. Car.cs:153.</summary>
    public const float ClutchTorqueBaseline = 900.0f;
    /// <summary>rad/s. Car.cs:154.</summary>
    public const float ClutchSlipMax = 20.0f;
    /// <summary>Car.cs:155.</summary>
    public const int ClutchSlipBaseline = 5;
    /// <summary>Car.cs:156.</summary>
    public const int ClutchNumDivisionsToMaxTorque = 300;

    // AIR RESISTANCE
    /// <summary>Car.cs:166.</summary>
    public const float AirResistanceCoefficientFront = 0.3f;
    /// <summary>Car.cs:167.</summary>
    public const float AirResistanceCoefficientSide = 0.6f;
    /// <summary>Car.cs:168.</summary>
    public const float AirResistanceAirDensity = 10.0f;

    // CONFIG
    /// <summary>N s per step, not scaled by the step (f_ReverseForce). Config.cs:20.</summary>
    public const float ReverseForce = 400.0f;
    /// <summary>Sand drag: impulse = -velocity * this, per step (f_SAND_impulse). Config.cs:22.</summary>
    public const float SandImpulse = 8.0f;
    /// <summary>Grip multiplier on grass (f_GRASS_Slippery). Config.cs:23.</summary>
    public const float GrassSlippery = 0.4f;
    /// <summary>Grip multiplier on sand (f_SAND_Slippery). Config.cs:24.</summary>
    public const float SandSlippery = 0.6f;
    /// <summary>Car sprite scale on the track. Config.cs:35.</summary>
    public const float CarTextureScale = 0.22f;
    /// <summary>The collision box is this fraction of the sprite. Config.cs:36.</summary>
    public const float CarCollisionSizeFactor = 0.95f;

    /// <summary>Surface code for grass (Car.cs:564; mask colour in assets/CarPhysicsFarseer/MANIFEST.md:8).</summary>
    public const short SurfaceGrass = 2;
    /// <summary>Surface code for sand (Car.cs:567, 585).</summary>
    public const short SurfaceSand = 3;

    // CAR SIZE (Game1.cs:128-130, 153)
    /// <summary>F1_90x240.png width, px. assets/CarPhysicsFarseer/MANIFEST.md:10.</summary>
    public const int CarSpriteWidthPx = 240;
    /// <summary>F1_90x240.png height, px. assets/CarPhysicsFarseer/MANIFEST.md:10.</summary>
    public const int CarSpriteHeightPx = 90;
    /// <summary>Car length on the track, px: (int)(texture width * scale) = 52 (i_car_height). Game1.cs:129.</summary>
    public static readonly int CarHeightPx = (int)(CarSpriteWidthPx * CarTextureScale);
    /// <summary>Car width on the track, px: (int)(texture height * scale) = 19 (i_car_width). Game1.cs:130.</summary>
    public static readonly int CarWidthPx = (int)(CarSpriteHeightPx * CarTextureScale);
    /// <summary>Width of an F1 car, m. Game1.cs:153.</summary>
    public const float CarWidthMetres = 1.8f;
    /// <summary>Metres per track pixel (f_pixelwidth). Game1.cs:153.</summary>
    public static readonly float MetresPerPixel = 1.0f / (CarWidthPx / CarWidthMetres);

    /// <summary>Collision box length, m (also f_wheelbase). Car.cs:187, 607.</summary>
    public static readonly float BoxLength = CarCollisionSizeFactor * MetresPerPixel * CarHeightPx;
    /// <summary>Collision box width, m. Car.cs:187.</summary>
    public static readonly float BoxWidth = CarCollisionSizeFactor * MetresPerPixel * CarWidthPx;
    /// <summary>Half the collision box width, m (f_halfcarwidth). Car.cs:608.</summary>
    public static readonly float HalfCarWidth = 0.5f * CarCollisionSizeFactor * MetresPerPixel * CarWidthPx;

    /// <summary>
    /// Body mass, kg: Farseer's density (Car.cs:186, CarMass / box area) times the box area.
    /// </summary>
    public const float Mass = CarMass;
    /// <summary>
    /// Body rotational inertia about the centre, kg m^2: Mass * (L^2 + W^2) / 12 for the
    /// BoxLength x BoxWidth rectangle (Car.cs:186-187). Assumed to be Farseer's polygon inertia.
    /// </summary>
    public static readonly float Inertia = Mass * (BoxLength * BoxLength + BoxWidth * BoxWidth) / 12f;

    // WHEEL GEOMETRY (InitialiseCar, Car.cs:350-380)
    private static readonly Vector2[] WheelOffsetsArray =
    {
        new(0.5f * MetresPerPixel * CarHeightPx, -0.5f * MetresPerPixel * CarWidthPx),  // FL, Car.cs:351
        new(0.5f * MetresPerPixel * CarHeightPx, 0.5f * MetresPerPixel * CarWidthPx),   // FR, Car.cs:352
        new(-0.5f * MetresPerPixel * CarHeightPx, -0.5f * MetresPerPixel * CarWidthPx), // RL, Car.cs:353
        new(-0.5f * MetresPerPixel * CarHeightPx, 0.5f * MetresPerPixel * CarWidthPx),  // RR, Car.cs:354
    };

    /// <summary>Wheel centres in the car frame, m, FL FR RL RR. Car.cs:351-354.</summary>
    public static IReadOnlyList<Vector2> WheelOffsets => WheelOffsetsArray;

    private readonly float[] _wheelDistance = new float[4];
    private readonly float[] _wheelAngle = new float[4];
    private readonly Vector2[] _wheelTangent = new Vector2[4];
    private readonly float[] _wheelInertia = new float[4];
    private readonly float _flywheelInertia;
    private readonly float _drivetrainInertia;

    // CURVES
    /// <summary>Engine torque curve, built as Car.cs:336.</summary>
    public TorqueCurve EngineTorqueCurve { get; }
    /// <summary>Clutch torque against slip, Car.cs:343.</summary>
    public FrictionSlipModel ClutchCurve { get; }
    /// <summary>Brake force against wheel speed, Car.cs:345.</summary>
    public FrictionSlipModel BrakeCurve { get; }
    /// <summary>Lateral tyre grip against slip, Car.cs:347.</summary>
    public FrictionSlipModel LateralCurve { get; }
    /// <summary>Longitudinal tyre grip against slip, Car.cs:348.</summary>
    public FrictionSlipModel LongitudinalCurve { get; }

    // STATE
    /// <summary>Gearbox; defaults to Automatic as Car.cs:25.</summary>
    public CarTransmission Transmission { get; set; } = CarTransmission.Automatic;

    /// <summary>
    /// Surface under each wheel, FL FR RL RR: 0 = default/tarmac, 2 = grass, 3 = sand
    /// (Car.cs:91, 562-570, 585-588). The host fills it from the track mask before Step.
    /// </summary>
    public short[] WheelSurface { get; } = new short[4];

    private float _steer, _clutch, _brake, _throttle; // Car.cs:42-45
    private float _rpm = EngineRpmStart;               // Car.cs:55
    private int _gear;                                 // Car.cs:81
    private float _flywheelAngularVelocity = FlywheelAngularVelocityStart; // Car.cs:74
    private float _clutchPlateAngularVelocity;         // Car.cs:159
    private float _clutchPlateFlywheelSlip;            // Car.cs:160
    private float _clutchPlateFlywheelAppliedTorque;   // Car.cs:161
    private float _engineRollingResistance = EngineRollingResistanceStart; // Car.cs:163

    private readonly float[] _wheelAngularVelocity = new float[4];   // Car.cs:92
    private readonly float[] _wheelOrientation = new float[4];       // Car.cs:93
    private readonly Vector2[] _wheelWorldPosition = new Vector2[4]; // Car.cs:100
    private readonly Vector2[] _forceWheel = new Vector2[4];         // Car.cs:104
    private readonly Vector2[] _impulseWorld = new Vector2[4];       // Car.cs:105
    private readonly Vector2[] _forceWorld = new Vector2[4];         // Car.cs:106
    private readonly float[] _wheelLoads = new float[4];             // Car.cs:108
    private readonly Vector2[] _forceCar = new Vector2[4];           // Car.cs:111
    private readonly Vector2[] _wheelSlip = new Vector2[4];          // Car.cs:536

    // Working copy of the body during a Step (see the class summary).
    private Vector2 _bodyPosition;
    private Vector2 _v;
    private float _w;

    // HUD STATE
    /// <summary>Engine rpm after the last step (floored at 1000, Car.cs:508-512).</summary>
    public float Rpm => _rpm;
    /// <summary>Gear, 0 = 1st .. 6 = 7th.</summary>
    public int GearIndex => _gear;
    /// <summary>Gear ratio of the current gear (without the differential). Car.cs:83.</summary>
    public float GearRatio => GearRatios[_gear];
    /// <summary>Slip velocity of each wheel in its own frame, m/s, last step. Car.cs:536-551.</summary>
    public IReadOnlyList<Vector2> WheelSlip => _wheelSlip;
    /// <summary>Load on each wheel, N. Car.cs:108, 383-389, 610-613.</summary>
    public IReadOnlyList<float> WheelLoad => _wheelLoads;
    /// <summary>Tyre force on each wheel in the car frame, N, last step. Car.cs:573-577.</summary>
    public IReadOnlyList<Vector2> WheelForceCar => _forceCar;
    /// <summary>Wheel spin, rad/s. Car.cs:92.</summary>
    public IReadOnlyList<float> WheelAngularVelocity => _wheelAngularVelocity;
    /// <summary>Wheel spin angle, 0..2pi rad. Car.cs:93, 859-884.</summary>
    public IReadOnlyList<float> WheelOrientation => _wheelOrientation;
    /// <summary>Wheel centres in world metres at the last step. Car.cs:540-543.</summary>
    public IReadOnlyList<Vector2> WheelWorldPosition => _wheelWorldPosition;
    /// <summary>Body speed, m/s, after the last step's impulses. Car.cs:903.</summary>
    public float SpeedMs { get; private set; }
    /// <summary>Body speed, mph. Car.cs:904.</summary>
    public float SpeedMph { get; private set; }
    /// <summary>
    /// Sum of the last step's impulses with no wheel point (air drag, Car.cs:425, and the reverse
    /// push, Car.cs:891), world N s, at the centre of mass. The host applies it along with the four
    /// wheel impulses.
    /// </summary>
    public Vector2 CentreImpulse { get; private set; }
    /// <summary>Steering angle of the front wheels, rad (positive = right). Car.cs:576.</summary>
    public float SteerAngle => _steer * SteerMaxAngle;
    /// <summary>Throttle 0..1 after the last step (f_THROTTLE). Car.cs:45.</summary>
    public float Throttle => _throttle;
    /// <summary>Brake 0..1 after the last step (f_BRAKE). Car.cs:44.</summary>
    public float Brake => _brake;
    /// <summary>Clutch 0..1 after the last step, 1 = engaged (f_CLUTCH). Car.cs:43.</summary>
    public float Clutch => _clutch;
    /// <summary>Steering -1..1 after the last step (f_STEER). Car.cs:42.</summary>
    public float Steer => _steer;

    /// <summary>InitialiseCar, Car.cs:333-391.</summary>
    public CarModel()
    {
        EngineTorqueCurve = new TorqueCurve(TorqueCurveSteps, EngineTorqueAtMinRpm, EngineTorqueMax, EngineTorqueAtMaxRpm,
            (int)EngineRpmMin, EngineRpmMaxTorque, (int)EngineRpmMax, TorqueCurveAngleAtMinRpm); // Car.cs:336

        _flywheelInertia = 0.5f * FlywheelMass * (FlywheelRadius * FlywheelRadius); // Car.cs:338
        _drivetrainInertia = 0.5f * DrivetrainMass * (DrivetrainIdealisedRadius * DrivetrainIdealisedRadius); // Car.cs:339
        for (int w = 0; w < 4; w++)
            _wheelInertia[w] = 0.5f * WheelMass[w] * (WheelRadius[w] * WheelRadius[w]); // Car.cs:340-341

        ClutchCurve = new FrictionSlipModel(ClutchTorqueMax, ClutchTorqueBaseline, ClutchSlipMax, ClutchSlipBaseline, ClutchNumDivisionsToMaxTorque); // Car.cs:343
        BrakeCurve = new FrictionSlipModel(MaxBrakeForce, BaseBrakeForce, BrakeSlipMaxForce, BrakeSlipMultiBaselineForce, BrakeSlipDivsToMax); // Car.cs:345
        LateralCurve = new FrictionSlipModel(MaxTyreForceLat, BaseTyreForceLat, TyreSlipMaxForceLat, LatTyreSlipMultiBaselineForce, LatTyreSlipDivsToMax); // Car.cs:347
        LongitudinalCurve = new FrictionSlipModel(MaxTyreForceLon, BaseTyreForceLon, TyreSlipMaxForceLon, LonTyreSlipMultiBaselineForce, LonTyreSlipDivsToMax); // Car.cs:348

        for (int i = 0; i < 4; i++) _wheelDistance[i] = WheelOffsetsArray[i].Length(); // Car.cs:356

        // Car.cs:358-379
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = WheelOffsetsArray[i];
            switch (i)
            {
                case 0: // Front left
                    _wheelAngle[i] = (float)Math.Atan((float)(p.Y / p.X)) + (3.0f * (MathF.PI / 2f));
                    break;
                case 1: // Front right
                    _wheelAngle[i] = -(float)Math.Atan((float)(p.X / p.Y));
                    break;
                case 2: // Rear left
                    _wheelAngle[i] = (float)Math.Atan((float)(-p.X / p.Y)) + MathF.PI;
                    break;
                case 3: // Rear right
                    _wheelAngle[i] = (float)Math.Atan((float)(p.Y / p.X)) + (MathF.PI / 2f);
                    break;
            }
        }
        // Car.cs:380. Quirk: with this sign the tangent's car-frame X is the negative of the
        // point velocity's X for a positive spin (Y is right); kept as the original.
        for (int i = 0; i < 4; i++)
            _wheelTangent[i] = new Vector2((float)Math.Cos((float)_wheelAngle[i]), -(float)Math.Sin((float)_wheelAngle[i]));

        // Equal weight distribution, Car.cs:383-389
        float mg = CarMass * G;
        _wheelLoads[0] = (0.5f * (1.0f - MassDistributionRear) * mg);
        _wheelLoads[1] = (0.5f * (1.0f - MassDistributionRear) * mg);
        _wheelLoads[2] = (0.5f * MassDistributionRear * mg);
        _wheelLoads[3] = (0.5f * MassDistributionRear * mg);
    }

    /// <summary>Car.cs:394-397.</summary>
    public static float RpmFromAngularVelocity(float angularVelocity) => (angularVelocity * 60.0f) / (2.0f * (float)Math.PI);

    /// <summary>Car.cs:399-402.</summary>
    public static float AngularVelocityFromRpm(float rpm) => (rpm * (float)Math.PI * 2.0f) / 60.0f;

    private float DriveRatio => GearRatios[_gear] * DifferentialRatio;

    /// <summary>
    /// One update: UpdateControls (Car.cs:265-322), then UpdateCarPhysics (Car.cs:405-898) and
    /// CalculateSpeed (Car.cs:900-905). Returns a new array of the four wheel impulses, FL FR RL RR;
    /// CentreImpulse holds this step's impulse at the centre of mass.
    /// </summary>
    /// <param name="dt">Frame time, s. The model integrates with h = min(dt, 1/30) (Game1.cs:306)
    /// wherever the original uses ElapsedGameTime.</param>
    public WheelImpulse[] Step(float dt, CarInput input, BodyState body)
    {
        float h = MathF.Min(dt, MaxStep); // Game1.cs:306

        UpdateControls(input);

        _bodyPosition = body.Position;
        _v = body.LinearVelocity;
        _w = body.AngularVelocity;
        CentreImpulse = Vector2.Zero;
        float rotation = body.Rotation; // Farseer only changes rotation in world.Step

        // AIR RESISTANCE (Car.cs:408-425)
        Vector2 carDirection = _v;
        float carSpeed = _v.Length();
        if (carDirection != Vector2.Zero)
            carDirection = Vector2.Normalize(carDirection);

        Vector2 carFacing = CarFrame.Rotate(Vector2.UnitX, rotation);

        float coefficient = Vector2.Dot(carFacing, carDirection);
        coefficient = MathF.Abs(coefficient);
        coefficient = 1.0f - coefficient;

        coefficient = AirResistanceCoefficientFront + (coefficient * (AirResistanceCoefficientSide - AirResistanceCoefficientFront));

        float airForce = 0.5f * coefficient * AirResistanceAirDensity * (carSpeed * carSpeed);

        ApplyCentreImpulse(-carDirection * airForce * h); // Car.cs:425

        // Current angular velocity of the clutch plate, FR (Car.cs:428-433)
        _clutchPlateAngularVelocity = _wheelAngularVelocity[3] * DriveRatio; // +ve if system driving forwards

        // Quirk (Car.cs:436): f_ENGINE_RPM == f_ENGINE_RPM_MIN compares the float rpm with the int min,
        // so it only fires when the rpm floor has just been applied.
        if (_brake > 0.0f && _rpm == EngineRpmMin) _clutch = 0.0f;

        // FLYWHEEL AND CLUTCH (Car.cs:439-503)
        _clutchPlateFlywheelSlip = _flywheelAngularVelocity - _clutchPlateAngularVelocity;
        bool applyAdditionalTorques = true;
        float additionalTorques = 0.0f;
        float flywheelAcceleration;
        if (_throttle > 0.0f)
        {
            float torqueFromEngine = EngineTorqueCurve.Calculate_Engine_Torque(_rpm, true, true);

            int initDir = 1;
            if (_clutchPlateFlywheelSlip < 0.0f) initDir = -1;

            flywheelAcceleration = torqueFromEngine / _flywheelInertia;
            _flywheelAngularVelocity += flywheelAcceleration * h;

            float newDelta = _flywheelAngularVelocity - _clutchPlateAngularVelocity;
            if ((initDir == 1 && newDelta < 0.0f) || (initDir == -1 && newDelta > 0.0f))
                applyAdditionalTorques = false;
        }
        else
        {
            // No throttle gives rolling resistance (Car.cs:460-462)
            _engineRollingResistance = EngineRollResistTorqueFactor * _rpm;
            additionalTorques -= _engineRollingResistance;
        }

        if (applyAdditionalTorques)
        {
            _clutchPlateFlywheelAppliedTorque = _clutch * -ClutchCurve.Calculate_Slip_Value(_clutchPlateFlywheelSlip);
            additionalTorques += _clutchPlateFlywheelAppliedTorque;

            if (additionalTorques >= 0.0f)
            {
                if (_clutchPlateFlywheelSlip >= 0.0f)
                {
                    flywheelAcceleration = additionalTorques / _flywheelInertia;
                    _flywheelAngularVelocity += flywheelAcceleration * h;
                }
                else
                {
                    flywheelAcceleration = additionalTorques / _flywheelInertia;
                    float angularV = flywheelAcceleration * h;
                    if (angularV > -_clutchPlateFlywheelSlip) angularV = -_clutchPlateFlywheelSlip;
                    _flywheelAngularVelocity += angularV;
                }
            }
            else
            {
                if (_clutchPlateFlywheelSlip <= 0.0f)
                {
                    flywheelAcceleration = additionalTorques / _flywheelInertia;
                    _flywheelAngularVelocity += flywheelAcceleration * h;
                }
                else
                {
                    flywheelAcceleration = additionalTorques / _flywheelInertia;
                    float angularV = flywheelAcceleration * h;
                    if (-angularV > _clutchPlateFlywheelSlip) angularV = -_clutchPlateFlywheelSlip;
                    _flywheelAngularVelocity += angularV;
                }
            }
        }

        _rpm = RpmFromAngularVelocity(_flywheelAngularVelocity); // Car.cs:505

        // Limit rpm drop (Car.cs:508-512). Quirk: there is no upper rpm clamp; above 19000 the
        // engine just gives no torque.
        if (_rpm < EngineRpmMin)
        {
            _rpm = EngineRpmMin;
            _flywheelAngularVelocity = AngularVelocityFromRpm(_rpm);
        }

        // Speed of the driven (rear) wheels from the clutch torque, FR (Car.cs:517-528)
        {
            float rearWheelRotationalSpeed = _wheelAngularVelocity[2];
            float rearWheelAcc = (-_clutchPlateFlywheelAppliedTorque * DriveRatio) / _drivetrainInertia;
            rearWheelRotationalSpeed += rearWheelAcc * h;
            _wheelAngularVelocity[2] = rearWheelRotationalSpeed;
            _wheelAngularVelocity[3] = _wheelAngularVelocity[2];
            _clutchPlateAngularVelocity = rearWheelRotationalSpeed * DriveRatio;
        }

        // TYRE CONTACTS (Car.cs:531-593)
        Vector2 slipRelativeGround = CarFrame.Rotate(-_v, -rotation); // Car.cs:531-532

        for (int w = 0; w < 4; w++)
        {
            _wheelWorldPosition[w] = CarFrame.Rotate(WheelOffsetsArray[w], rotation) + _bodyPosition; // Car.cs:540-543

            Vector2 slip = slipRelativeGround;
            slip -= _wheelTangent[w] * (_wheelDistance[w] * _w); // Car.cs:546 (sees earlier wheels' impulses)
            // Rotate front wheels further (Car.cs:548-549)
            if (w == 0 || w == 1)
                slip = CarFrame.Rotate(slip, -_steer * SteerMaxAngle);
            // Add the slip of the wheel rotation (Car.cs:551)
            slip.X += _wheelAngularVelocity[w] * WheelRadius[w];
            _wheelSlip[w] = slip;

            // Car.cs:556-571. With no load the previous step's force is kept, as the original.
            if (_wheelLoads[w] > 0.0f)
            {
                _forceWheel[w] = new Vector2(
                    _wheelLoads[w] * LongitudinalCurve.Calculate_Slip_Value(slip.X),
                    _wheelLoads[w] * LateralCurve.Calculate_Slip_Value(slip.Y));

                // Sand and grass (Car.cs:562-570)
                switch (WheelSurface[w])
                {
                    case SurfaceGrass:
                        _forceWheel[w] *= GrassSlippery;
                        break;
                    case SurfaceSand:
                        _forceWheel[w] *= SandSlippery;
                        break;
                }
            }

            _forceCar[w] = _forceWheel[w];
            if (w == 0 || w == 1)
                _forceCar[w] = CarFrame.Rotate(_forceCar[w], _steer * SteerMaxAngle); // Car.cs:574-577
            _forceWorld[w] = CarFrame.Rotate(_forceCar[w], rotation); // Car.cs:578-579

            _impulseWorld[w] = _forceWorld[w] * h; // Car.cs:582

            // Sand (Car.cs:585-588). Quirk: this drag impulse is not scaled by the step.
            if (WheelSurface[w] == SurfaceSand)
                _impulseWorld[w] += -_v * SandImpulse;

            ApplyImpulse(_impulseWorld[w], _wheelWorldPosition[w]); // Car.cs:591
        }

        // WEIGHT DISTRIBUTION (Car.cs:598-613)
        float rotTorqueLongitudinal = 0.0f;
        float rotTorqueLateral = 0.0f;
        // Quirk (Car.cs:601-605): assigns rather than sums, so only wheel 3 (RR) survives the loop.
        for (int w = 0; w < 4; w++)
        {
            rotTorqueLongitudinal = _forceCar[w].X * CoGHeight;
            rotTorqueLateral = _forceCar[w].Y * CoGHeight;
        }
        float mgTotal = CarMass * G;
        float wheelbase = BoxLength;       // Car.cs:607
        float halfCarWidth = HalfCarWidth; // Car.cs:608

        _wheelLoads[0] = (0.5f * (1.0f - MassDistributionRear) * mgTotal) - (rotTorqueLongitudinal / (wheelbase * MassDistributionRear)) + (rotTorqueLateral / halfCarWidth);
        _wheelLoads[1] = (0.5f * (1.0f - MassDistributionRear) * mgTotal) - (rotTorqueLongitudinal / (wheelbase * MassDistributionRear)) - (rotTorqueLateral / halfCarWidth);
        _wheelLoads[2] = (0.5f * MassDistributionRear * mgTotal) + (rotTorqueLongitudinal / (wheelbase * (1.0f - MassDistributionRear))) + (rotTorqueLateral / halfCarWidth);
        _wheelLoads[3] = (0.5f * MassDistributionRear * mgTotal) + (rotTorqueLongitudinal / (wheelbase * (1.0f - MassDistributionRear))) - (rotTorqueLateral / halfCarWidth);

        // ROAD TORQUE : FRONT (Car.cs:624-666)
        float torqueOnFrontWheels = 0.0f;
        torqueOnFrontWheels -= _forceWheel[0].X * WheelRadius[0];
        torqueOnFrontWheels -= _forceWheel[1].X * WheelRadius[1];

        float frontWheelRotationSpeed = _wheelAngularVelocity[0];
        if ((torqueOnFrontWheels >= 0.0f && _wheelSlip[0].X >= 0.0f) || (torqueOnFrontWheels < 0.0f && _wheelSlip[0].X < 0.0f))
        {
            // Add the rotation force as in same direction
            float accWheels = torqueOnFrontWheels / (_wheelInertia[0] + _wheelInertia[1]);
            frontWheelRotationSpeed += accWheels * h;
        }
        else
        {
            float accWheels = torqueOnFrontWheels / (_wheelInertia[0] + _wheelInertia[1]);
            float accFrame = accWheels * h;

            // Quirk (Car.cs:640-663): clamps a change in rad/s against a slip in m/s.
            if (_wheelSlip[0].X < 0.0f)
            {
                if (accFrame >= 0.0f)
                {
                    if (_wheelSlip[0].X + accFrame > 0.0f) accFrame = -_wheelSlip[0].X;
                }
                // else: "Shouldn't get here" (Car.cs:648)
            }
            else
            {
                if (accFrame < 0.0f)
                {
                    if (_wheelSlip[0].X + accFrame < 0.0f) accFrame = -_wheelSlip[0].X;
                }
                // else: "Shouldn't get here" (Car.cs:660)
            }

            frontWheelRotationSpeed += accFrame;
        }

        // ROAD TORQUE : REAR (Car.cs:672-763)
        float torqueOnDriveWheels = 0.0f;
        torqueOnDriveWheels -= _forceWheel[2].X * WheelRadius[2];
        torqueOnDriveWheels -= _forceWheel[3].X * WheelRadius[3];

        if ((torqueOnDriveWheels >= 0.0f && _wheelSlip[2].X >= 0.0f) || (torqueOnDriveWheels < 0.0f && _wheelSlip[2].X < 0.0f))
        {
            float rearWheelV = _wheelAngularVelocity[2];
            float accRearWheels = torqueOnDriveWheels / _drivetrainInertia;
            rearWheelV += accRearWheels * h;

            _wheelAngularVelocity[2] = rearWheelV;
            _wheelAngularVelocity[3] = _wheelAngularVelocity[2];
            _clutchPlateAngularVelocity = rearWheelV * DriveRatio;
        }
        else
        {
            float rearWheelV = _wheelAngularVelocity[2];
            float accRearWheels = torqueOnDriveWheels / _drivetrainInertia;
            float accWheelFrame = accRearWheels * h;

            if (_wheelSlip[2].X < 0.0f)
            {
                if (accWheelFrame >= 0.0f)
                {
                    if (_wheelSlip[2].X + accWheelFrame > 0.0f) accWheelFrame = -_wheelSlip[2].X;
                }
                // else: "Shouldn't get here" (Car.cs:708)
            }
            else
            {
                if (accWheelFrame < 0.0f)
                {
                    if (_wheelSlip[2].X + accWheelFrame < 0.0f) accWheelFrame = -_wheelSlip[2].X;
                }
                // else: "Shouldn't get here" (Car.cs:720)
            }

            // Quirk (Car.cs:725): adds the unclamped acceleration, so the clamp above has no effect.
            rearWheelV += accRearWheels * h;

            _wheelAngularVelocity[2] = rearWheelV;
            _wheelAngularVelocity[3] = _wheelAngularVelocity[2];
            _clutchPlateAngularVelocity = rearWheelV * DriveRatio;
        }

        // BRAKE TORQUE : FRONT (Car.cs:771-802)
        _wheelAngularVelocity[0] = frontWheelRotationSpeed;
        _wheelAngularVelocity[1] = _wheelAngularVelocity[0];

        // (f_direction_wheel, Car.cs:774, is dropped: unused, and NaN at 0 rad/s.)

        // Can model as one wheel, as two wheels would be double inertia, double force.
        float brakeForce = (_brake * (1.0f - BrakeBiasRear)) * (BrakeBaseForce + BrakeCurve.Calculate_Slip_Value(MathF.Abs(frontWheelRotationSpeed)));
        float brakeAcc = (brakeForce * WheelRadius[0]) / (_wheelInertia[0] + _wheelInertia[1]);
        float wheelDeltaV = brakeAcc * h;

        if (wheelDeltaV > MathF.Abs(frontWheelRotationSpeed))
        {
            // Stop the wheels! Quirk (Car.cs:784-785 then 801-802): the local speed is not zeroed,
            // so the assignment after this if/else puts the old speed back.
            _wheelAngularVelocity[0] = 0.0f;
            _wheelAngularVelocity[1] = _wheelAngularVelocity[0];
        }
        else
        {
            if (frontWheelRotationSpeed >= 0.0f)
                frontWheelRotationSpeed -= wheelDeltaV;
            else
                frontWheelRotationSpeed += wheelDeltaV;
        }

        _wheelAngularVelocity[0] = frontWheelRotationSpeed;
        _wheelAngularVelocity[1] = _wheelAngularVelocity[0];

        // BRAKE TORQUE : REAR (Car.cs:812-853)
        float rearWheelRotationSpeed = _wheelAngularVelocity[2]; // should be the same as 3

        // (f_direction_wheel, Car.cs:814, is dropped: unused, and NaN at 0 rad/s.)

        brakeForce = (_brake * BrakeBiasRear) * (BrakeBaseForce + BrakeCurve.Calculate_Slip_Value(MathF.Abs(rearWheelRotationSpeed)));
        brakeAcc = (brakeForce * WheelRadius[2]) / _drivetrainInertia;
        wheelDeltaV = brakeAcc * h;

        if (wheelDeltaV > MathF.Abs(rearWheelRotationSpeed))
        {
            rearWheelRotationSpeed = 0.0f; // Stop the wheels!
        }
        else
        {
            if (rearWheelRotationSpeed >= 0.0f)
                rearWheelRotationSpeed -= brakeAcc * h;
            else
                rearWheelRotationSpeed += brakeAcc * h;
        }

        _wheelAngularVelocity[2] = rearWheelRotationSpeed;
        _wheelAngularVelocity[3] = _wheelAngularVelocity[2];
        _clutchPlateAngularVelocity = rearWheelRotationSpeed * DriveRatio;

        // WHEEL ORIENTATION (Car.cs:859-884)
        const float TwoPi = MathF.PI * 2f; // MathHelper.TwoPi
        for (int w = 0; w < 4; w++)
        {
            _wheelOrientation[w] += _wheelAngularVelocity[w] * h;

            if (_wheelOrientation[w] >= TwoPi)
            {
                bool pass = false;
                while (!pass)
                {
                    _wheelOrientation[w] -= TwoPi;
                    if (_wheelOrientation[w] < TwoPi)
                        pass = true;
                }
            }

            if (_wheelOrientation[w] < 0.0f)
            {
                bool pass = false;
                while (!pass)
                {
                    _wheelOrientation[w] += TwoPi;
                    if (_wheelOrientation[w] >= 0.0f)
                        pass = true;
                }
            }
        }

        // REVERSE (Car.cs:887-892). Quirk: a fixed impulse per step, not scaled by the step.
        if (input.Reverse)
        {
            Vector2 reverseImpulse = -Vector2.UnitX * ReverseForce;
            reverseImpulse = CarFrame.Rotate(reverseImpulse, rotation);
            ApplyCentreImpulse(reverseImpulse);
        }

        // CalculateSpeed (Car.cs:900-905): speed of the car, not the wheels
        SpeedMs = _v.Length();
        SpeedMph = (SpeedMs * 3600.0f) / 1609.33f;

        // (The diagnostics message at Car.cs:897 is dropped.)

        var result = new WheelImpulse[4];
        for (int w = 0; w < 4; w++)
            result[w] = new WheelImpulse(_impulseWorld[w], _wheelWorldPosition[w]);
        return result;
    }

    /// <summary>UpdateControls, Car.cs:265-322.</summary>
    private void UpdateControls(CarInput input)
    {
        // The original also writes b_JustChangedUp / b_JustChangedDown back into the shared input
        // state (Car.cs:276, 286, 295, 299, 307, 311). Those flags are rebuilt from the pad every
        // frame before they are read again (Game1.cs:463-470), so the writes have no effect and are
        // not ported; CarInput is immutable.
        switch (Transmission)
        {
            case CarTransmission.Manual:
                if (input.ShiftUp)
                {
                    _gear++;
                    if (_gear >= NumGears) _gear--;
                }

                if (input.ShiftDown)
                {
                    _gear--;
                    if (_gear < 0) _gear = 0;
                }
                break;

            case CarTransmission.Automatic:
                if (_rpm > AutoUpshiftRpmFraction * EngineRpmMax)
                {
                    _gear++;
                    if (_gear >= NumGears) _gear--;
                }
                else
                {
                    if (_rpm < GearsLowerRpmChangeLimit)
                    {
                        _gear--;
                        if (_gear < 0) _gear = 0;
                    }
                }
                break;
        }

        _steer = input.Steering;
        _clutch = input.Clutch;
        _brake = input.Brake;
        _throttle = input.Throttle;
    }

    /// <summary>Farseer ApplyLinearImpulse(impulse, point) on the working copy.</summary>
    private void ApplyImpulse(Vector2 impulse, Vector2 point)
    {
        _v += impulse / Mass;
        _w += CarFrame.Cross(point - _bodyPosition, impulse) / Inertia;
    }

    /// <summary>Farseer ApplyLinearImpulse(impulse) at the centre of mass, recorded in CentreImpulse.</summary>
    private void ApplyCentreImpulse(Vector2 impulse)
    {
        _v += impulse / Mass;
        CentreImpulse += impulse;
    }
}
