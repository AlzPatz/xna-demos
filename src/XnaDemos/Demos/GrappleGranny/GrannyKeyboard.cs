using System.Numerics;

namespace XnaDemos.Demos.GrappleGranny;

/// <summary>
/// Port addition: the pure maths behind Grapple Granny's keyboard controls. The keyboard only
/// produces the values a mouse drag or a mouse press would have produced; no physics value changes.
///
/// Screen space is Y down. Angles are degrees anticlockwise on screen from +X (right), so 45 is
/// up-right and the direction vector is (cos a, -sin a).
/// </summary>
internal static class GrannyKeyboard
{
    /// <summary>Launch direction turn rate, degrees per second (Left/A anticlockwise, Right/D clockwise).</summary>
    public const float LaunchTurnRateDegPerSec = 90f;
    /// <summary>The launch direction each launch starts at: up-right.</summary>
    public const float LaunchStartDeg = 45f;
    /// <summary>Pull distance change, px per second (Up/W longer, Down/S shorter).</summary>
    public const float LaunchPullRate = 200f;
    /// <summary>The pull distance each launch starts at, px.</summary>
    public const float LaunchStartDistance = 120f;

    /// <summary>How far from Granny the keyboard grapple aims, world px.</summary>
    public const float GrappleReach = 600f;
    /// <summary>The keyboard grapple's angle above horizontal, degrees.</summary>
    public const float GrappleElevationDeg = 60f;

    /// <summary>Unit vector for an angle in degrees (anticlockwise on screen from +X).</summary>
    public static Vector2 Direction(float deg)
    {
        double r = deg * Math.PI / 180.0;
        return new Vector2((float)Math.Cos(r), -(float)Math.Sin(r));
    }

    /// <summary>The launch angle after one step; <paramref name="dir"/> +1 anticlockwise, -1 clockwise. Wrapped to [0, 360).</summary>
    public static float StepLaunchAngle(float deg, int dir, float dt)
    {
        float a = (deg + dir * LaunchTurnRateDegPerSec * dt) % 360f;
        if (a < 0f) a += 360f;
        return a;
    }

    /// <summary>The pull distance after one step; <paramref name="dir"/> +1 longer, -1 shorter. Kept in [0, max].</summary>
    public static float StepLaunchDistance(float distance, int dir, float dt, float max) =>
        Math.Clamp(distance + dir * LaunchPullRate * dt, 0f, max);

    /// <summary>
    /// What the mouse launch code works out from a drag (GrappleGrannyDemo.UpdateLaunch): the unit
    /// vector from the drag's end back to its start (a slingshot), and the drag's length. A zero drag
    /// keeps a zero vector.
    /// </summary>
    public static (Vector2 Unit, float Distance) DragLaunch(Vector2 initial, Vector2 end)
    {
        Vector2 unit = initial - end;
        float distance = unit.Length();
        if (distance > 0f) unit = Vector2.Normalize(unit);
        return (unit, distance);
    }

    /// <summary>
    /// The mouse drag that launches along <paramref name="deg"/> with pull <paramref name="distance"/>
    /// from <paramref name="initial"/>: its end point, and the unit vector and distance the mouse code
    /// would derive from it.
    /// </summary>
    public static (Vector2 End, Vector2 Unit, float Distance) KeyboardLaunch(Vector2 initial, float deg, float distance)
    {
        Vector2 end = initial - Direction(deg) * distance;
        var (unit, d) = DragLaunch(initial, end);
        return (end, unit, d);
    }

    /// <summary>
    /// The keyboard grapple's direction: 60 degrees above horizontal, facing Granny's horizontal
    /// velocity (right when it is zero).
    /// </summary>
    public static Vector2 GrappleDirection(float velocityX)
    {
        var d = Direction(GrappleElevationDeg);
        if (velocityX < 0f) d.X = -d.X;
        return d;
    }

    /// <summary>
    /// The keyboard grapple target in the screen space TryStartGrapple takes from the mouse: the
    /// world point 600 px from Granny along <see cref="GrappleDirection"/>. With the fixed camera
    /// the screen is the world; with the follow camera Granny is drawn at the screen centre, so
    /// the point is shifted by (centre - Granny).
    /// </summary>
    public static Vector2 GrappleTarget(Vector2 grannyPosition, float velocityX, bool followCamera)
    {
        Vector2 world = grannyPosition + GrappleDirection(velocityX) * GrappleReach;
        return followCamera ? world - grannyPosition + GrapplingHook.FollowCameraCentre : world;
    }
}
