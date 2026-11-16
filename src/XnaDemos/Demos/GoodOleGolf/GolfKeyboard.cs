using System.Numerics;

namespace XnaDemos.Demos.GoodOleGolf;

/// <summary>Who started the current swing; that input owns it until its release.</summary>
public enum GolfSwingOwner { None, Mouse, Keyboard }

/// <summary>
/// Port addition: the pure maths behind Good Ole Golf's keyboard controls. Nothing here touches the
/// swing or ball constants; the keyboard only synthesises the pointer the mouse would have given.
///
/// Sign convention: <see cref="NormalSwing"/> aims along the drag, end minus start
/// (SwingControl.cs:128-130 here), and launches the ball along that unit vector
/// (BallLaunchVelocity = UnitDirection * HitPowerScaler * ShotForce, SwingControl.cs:183). Velocity is
/// in screen space, Y down: gravity adds +Y (GolfBall.cs:112), and every hole's tee is at the left
/// (GolfLevel.Tee = (44, 431)) so the hole lies towards +X. An aim angle a above the horizontal is
/// therefore the drag vector (cos a, -sin a): 45 degrees is a drag up and to the right, which
/// launches the ball up and forward exactly as that mouse drag would.
/// </summary>
public static class GolfKeyboard
{
    /// <summary>Aim rotation, degrees per second, while Space is held.</summary>
    public const float AimRateDegPerSec = 90f;
    /// <summary>The aim every keyboard shot starts at, degrees above horizontal.</summary>
    public const float AimStartDeg = 45f;
    /// <summary>Shallowest keyboard aim: flat along the ground, forward.</summary>
    public const float AimMinDeg = 0f;
    /// <summary>Steepest keyboard aim: straight up.</summary>
    public const float AimMaxDeg = 90f;
    /// <summary>Length of the synthesised drag, px.</summary>
    public const float AimDragLength = 100f;
    /// <summary>View pan speed, canvas px per second.</summary>
    public const float PanSpeed = 600f;

    /// <summary>The aim after one step: <paramref name="dir"/> +1 steeper (Up/W), -1 shallower (Down/S), 0 still.</summary>
    public static float StepAim(float aimDeg, int dir, float dt)
    {
        float a = aimDeg + dir * AimRateDegPerSec * dt;
        return Math.Clamp(a, AimMinDeg, AimMaxDeg);
    }

    /// <summary>Unit launch direction for an aim angle, screen space (Y down, forward = +X).</summary>
    public static Vector2 AimDirection(float aimDeg)
    {
        double r = aimDeg * Math.PI / 180.0;
        return new Vector2((float)Math.Cos(r), -(float)Math.Sin(r));
    }

    /// <summary>The pointer a mouse would be at: the press point plus a 100 px drag at the aim.</summary>
    public static Vector2 AimPointer(Vector2 pressPoint, float aimDeg) =>
        pressPoint + AimDirection(aimDeg) * AimDragLength;

    /// <summary>
    /// The view focus after one step of keyboard pan (<paramref name="dir"/> +1 right, -1 left),
    /// clamped as the mouse-drag pan clamps it (GoodOleGolfDemo's ViewingLevel pan).
    /// </summary>
    public static Vector2 Pan(Vector2 focus, int dir, float dt, int levelWidth, int levelHeight)
    {
        focus.X += dir * PanSpeed * dt;
        if (focus.X < 0) focus.X = 0;
        if (focus.X > levelWidth - 1) focus.X = levelWidth - 1;
        if (focus.Y < 0) focus.Y = 0;
        if (focus.Y > levelHeight - 1) focus.Y = levelHeight - 1;
        return focus;
    }
}
