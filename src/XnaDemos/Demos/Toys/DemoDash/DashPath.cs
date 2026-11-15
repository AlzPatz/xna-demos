using System.Numerics;

namespace XnaDemos.Demos.Toys.DemoDash;

/// <summary>
/// The path maths of legacy/DemoDash/DEMO Dash/Game1.cs, as pure functions with the original's
/// float/double mix kept.
/// </summary>
public static class DashPath
{
    /// <summary>Distance of the bezier control point from the hop's midpoint. legacy Game1.cs:72</summary>
    public const float BezLength = 300.0f;

    /// <summary>
    /// Control point of the quadratic bezier from <paramref name="p0"/> to <paramref name="p2"/>:
    /// the midpoint pushed <paramref name="bezlength"/> along the perpendicular. legacy Game1.cs:181-186
    /// </summary>
    public static Vector2 ControlPoint(Vector2 p0, Vector2 p2, float bezlength = BezLength)
    {
        float a = p2.X - p0.X;
        float b = p2.Y - p0.Y;
        float c = (float)Math.Sqrt((double)((a * a) + (b * b)));
        float bezierX = p0.X + (a / 2.0f) - (bezlength * (b / c));
        float bezierY = p0.Y + (b / 2.0f) + (bezlength * (a / c));
        return new Vector2(bezierX, bezierY);
    }

    /// <summary>Sine ease-in-out of the linear counter x (0..1). legacy Game1.cs:202</summary>
    public static float CurveEase(float x) =>
        (float)(Math.Sin((double)((-Math.PI / 2.0f) + (x * Math.PI))) + 1.0f) / 2.0f;

    /// <summary>(1-t)^2 p0 + 2(1-t)t ctrl + t^2 p2. legacy Game1.cs:204-210</summary>
    public static Vector2 Quadratic(Vector2 p0, Vector2 ctrl, Vector2 p2, float t)
    {
        float x = (((1.0f - t) * (1.0f - t)) * p0.X) + (2.0f * (1.0f - t) * t * ctrl.X) + ((t * t) * p2.X);
        float y = (((1.0f - t) * (1.0f - t)) * p0.Y) + (2.0f * (1.0f - t) * t * ctrl.Y) + ((t * t) * p2.Y);
        return new Vector2(x, y);
    }

    /// <summary>Dash ease: cos(-PI/2 + PI/2 * x), fast start, slow finish. legacy Game1.cs:214</summary>
    public static float DashEase(float x) =>
        (float)Math.Cos((-Math.PI / 2.0f) + ((Math.PI / 2.0f) * x));

    /// <summary>Straight dash position p0 + (A, B) * t. legacy Game1.cs:215-216</summary>
    public static Vector2 Dash(Vector2 p0, Vector2 p2, float t)
    {
        float a = p2.X - p0.X;
        float b = p2.Y - p0.Y;
        return new Vector2(p0.X + (a * t), p0.Y + (b * t));
    }
}
