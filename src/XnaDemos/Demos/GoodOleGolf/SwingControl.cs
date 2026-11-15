using System.Numerics;

namespace XnaDemos.Demos.GoodOleGolf;

/// <summary>PressHoldFlick_State (SwingControl.cs:51).</summary>
public enum SwingState { Nothing, Pressing, Flicking, Firing, Fired }

/// <summary>SwingStage (SwingControl.cs:52).</summary>
public enum SwingStage { PullBack, DownSwing, UpSwing, HeldHigh }

/// <summary>
/// The full swing: a port of NormalSwing_PressHoldFlick (SwingControl.cs:55-249, in
/// legacy/GoodOleGolf/GoodOleGolf/GoodOleGolf/). Press to start the power bar, hold while it swings
/// between 0 and 1000 ms, drag to aim, release to swing. The arm pulls back and comes down over two
/// cosine-eased 300 ms halves; the ball launches when the down swing ends, then the arm follows
/// through.
///
/// The touch input becomes the left mouse button: pressedThisStep = a new touch (TimeTouched == 0),
/// isDown = a touch is present, pointer = the touch position.
///
/// Putting (PuttingSwing_SwipeBy, SwingControl.cs:253-273) is an empty stub in the original and is
/// never reached, because GolfBall.isongreen is never set; it is not ported, so every shot is a
/// full swing.
///
/// Port guard: a zero-length drag made the original normalise a zero vector (SwingControl.cs:126-127),
/// giving a NaN launch and losing the ball. Here a zero drag aims with a zero vector instead: the
/// shot still counts and the ball stays where it is.
/// </summary>
public sealed class NormalSwing
{
    /// <summary>Radians. SwingControl.cs:61.</summary>
    public const float MaxAngle = (float)(Math.PI * 0.85f);
    /// <summary>ms for the power bar to fill. SwingControl.cs:62.</summary>
    public const float TimeForMaximum = 1000.0f;
    /// <summary>ms per half of the swing. SwingControl.cs:68.</summary>
    public const float TimeForHalfSwing = 300.0f;
    /// <summary>Launch speed at full power, m/s. GlobalVariables.cs:36.</summary>
    public const float HitPowerScaler = 25.0f;

    private int _direction = 1;
    private float _shotDirection;
    private float _swingTime;
    private Vector2 _startPosition;
    private Vector2 _endPosition;
    private Vector2 _unitDirection;
    private bool _justStartSwing;
    private bool _justFired;

    public NormalSwing()
    {
        Reset();
    }

    public SwingState State { get; private set; }
    public SwingStage Stage { get; private set; }
    public float ArmAngle { get; private set; }
    /// <summary>The power bar, ms (0..1000).</summary>
    public float TimeHeld { get; private set; }
    public float ShotForce { get; private set; }
    public Vector2 BallLaunchVelocity { get; set; }
    public bool SwingJustStarted { get; set; }
    public bool HasInitialSwingFinished { get; set; }
    public bool StillFinishingSwing { get; set; }
    /// <summary>The aim (unit drag direction) worked out at release.</summary>
    public Vector2 UnitDirection => _unitDirection;

    /// <summary>SwingControl.cs:156: the pull back over the first half, t in ms.</summary>
    public static float PullBackAngle(float t, float force, float dir) =>
        dir * force * ((float)((Math.Cos((double)(Math.PI + (t * (Math.PI / TimeForHalfSwing)))) + 1.0) / 2.0) * MaxAngle);

    /// <summary>SwingControl.cs:173: the down swing, s = ms since it started.</summary>
    public static float DownSwingAngle(float s, float force, float dir) =>
        dir * force * (MaxAngle - (((float)(Math.Cos((double)(Math.PI + (s * (Math.PI / (2.0f * TimeForHalfSwing))))) + 1.0)) * MaxAngle));

    /// <summary>SwingControl.cs:200: the follow through, s = ms since it started.</summary>
    public static float UpSwingAngle(float s, float force, float dir) =>
        dir * force * ((((float)(Math.Cos((double)(Math.PI + (s * (Math.PI / (2.0f * TimeForHalfSwing))))) + 1.0)) * -MaxAngle));

    /// <summary>SwingControl.cs:204: held high after the follow through (no direction, as original).</summary>
    public static float HeldHighAngle(float force) => force * -MaxAngle;

    /// <summary>One update (SwingControl.cs:84-212); dtMs in milliseconds.</summary>
    public void Update(float dtMs, bool pressedThisStep, bool isDown, Vector2 pointer)
    {
        switch (State)
        {
            case SwingState.Nothing:
                if (pressedThisStep)
                {
                    State = SwingState.Pressing;
                    _startPosition = pointer;
                    // The original starts at 0 (:93): the first held step clamps to 0 and flips to +1.
                    _direction = 0;
                }
                break;

            case SwingState.Pressing:
                if (isDown)
                {
                    if (_direction == 1)
                    {
                        TimeHeld += dtMs;
                        if (TimeHeld > TimeForMaximum)
                        {
                            TimeHeld = TimeForMaximum;
                            _direction = -1;
                        }
                    }
                    else
                    {
                        TimeHeld -= dtMs;
                        if (TimeHeld < 0.0f)
                        {
                            TimeHeld = 0.0f;
                            _direction = 1;
                        }
                    }
                    _endPosition = pointer;
                }
                else
                {
                    State = SwingState.Flicking;
                }
                break;

            case SwingState.Flicking:
                {
                    Vector2 drag = _endPosition - _startPosition;
                    // Port guard (see the class comment): zero drag gives a zero aim, not NaN.
                    _unitDirection = drag == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(drag);
                    _shotDirection = _unitDirection.X >= 0 ? 1.0f : -1.0f;
                    ShotForce = TimeHeld / TimeForMaximum;
                    _justStartSwing = true;
                    State = SwingState.Firing;
                    Stage = SwingStage.PullBack;
                }
                break;

            case SwingState.Firing:
                if (_justStartSwing)
                {
                    _justStartSwing = false;
                    ArmAngle = 0.0f;
                    _swingTime = 0.0f;
                    Stage = SwingStage.PullBack;
                }

                switch (Stage)
                {
                    case SwingStage.PullBack:
                        _swingTime += dtMs;
                        if (_swingTime > TimeForHalfSwing)
                        {
                            _swingTime = TimeForHalfSwing;
                            Stage = SwingStage.DownSwing;
                        }
                        ArmAngle = PullBackAngle(_swingTime, ShotForce, _shotDirection);
                        if (Stage == SwingStage.DownSwing) _swingTime = 0.0f;
                        break;

                    case SwingStage.DownSwing:
                        _swingTime += dtMs;
                        if (_swingTime > TimeForHalfSwing)
                        {
                            _swingTime = TimeForHalfSwing;
                            State = SwingState.Fired;
                            _justFired = true;
                            Stage = SwingStage.UpSwing;
                        }
                        ArmAngle = DownSwingAngle(_swingTime, ShotForce, _shotDirection);
                        if (Stage == SwingStage.UpSwing) _swingTime = 0.0f;
                        break;
                }
                break;

            case SwingState.Fired:
                if (_justFired)
                {
                    _justFired = false;
                    HasInitialSwingFinished = true;
                    StillFinishingSwing = true;
                    // :186
                    BallLaunchVelocity = _unitDirection * HitPowerScaler * ShotForce;
                }

                switch (Stage)
                {
                    case SwingStage.UpSwing:
                        _swingTime += dtMs;
                        if (_swingTime > TimeForHalfSwing)
                        {
                            _swingTime = TimeForHalfSwing;
                            Stage = SwingStage.HeldHigh;
                        }
                        ArmAngle = UpSwingAngle(_swingTime, ShotForce, _shotDirection);
                        break;

                    case SwingStage.HeldHigh:
                        ArmAngle = HeldHighAngle(ShotForce);
                        StillFinishingSwing = false;
                        break;
                }
                break;
        }
    }

    /// <summary>
    /// The power bar width fraction the original drew (SwingControl.cs:214-235): TimeHeld while
    /// pressing, the shot force after release, nothing before a press (null).
    /// </summary>
    public float? PowerBarFraction => State switch
    {
        SwingState.Nothing => null,
        SwingState.Pressing => TimeHeld / TimeForMaximum,
        _ => ShotForce,
    };

    /// <summary>SwingControl.cs:237-249.</summary>
    public void Reset()
    {
        State = SwingState.Nothing;
        Stage = SwingStage.PullBack;
        _swingTime = 0.0f;
        ArmAngle = 0.0f;
        TimeHeld = 0.0f;
        _direction = 1;
        _justStartSwing = false;
        _justFired = false;
    }
}
