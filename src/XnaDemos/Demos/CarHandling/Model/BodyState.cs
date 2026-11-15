using System.Numerics;

namespace XnaDemos.Demos.CarHandling.Model;

/// <summary>
/// The car's rigid body as the physics world reports it (what Farseer's Body gave Car.cs).
/// Units are the physics world's: metres, radians, m/s and rad/s. The body position is
/// MetresPerPixel * track pixels (Car.cs:192, legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Car/Car.cs).
///
/// Convention (as XNA, y down): Rotation 0 faces +X; positive rotation turns +X toward +Y, i.e.
/// clockwise on screen. A car-frame vector v goes to world as CarFrame.Rotate(v, Rotation)
/// = (x cos a - y sin a, x sin a + y cos a), the same as XNA's Vector2.Transform(v,
/// Matrix.CreateRotationZ(a)). In the car frame +X is forward and +Y is to the car's right.
/// </summary>
/// <param name="Position">Centre of mass, world metres.</param>
/// <param name="Rotation">Heading, radians (see the convention above).</param>
/// <param name="LinearVelocity">World m/s.</param>
/// <param name="AngularVelocity">rad/s, positive = clockwise on screen.</param>
public readonly record struct BodyState(Vector2 Position, float Rotation, Vector2 LinearVelocity, float AngularVelocity);

/// <summary>
/// An impulse for the physics world to apply at a point (Farseer's ApplyLinearImpulse(impulse,
/// point), Car.cs:591).
/// </summary>
/// <param name="Impulse">World N s.</param>
/// <param name="Point">World metres.</param>
public readonly record struct WheelImpulse(Vector2 Impulse, Vector2 Point);

/// <summary>Frame maths shared by the car model and its host (convention on BodyState).</summary>
public static class CarFrame
{
    /// <summary>
    /// Rotates v by a radians: (x cos a - y sin a, x sin a + y cos a), as XNA
    /// Vector2.Transform(v, Matrix.CreateRotationZ(a)).
    /// </summary>
    public static Vector2 Rotate(Vector2 v, float a)
    {
        float c = MathF.Cos(a);
        float s = MathF.Sin(a);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// <summary>2D cross product a.X * b.Y - a.Y * b.X (Farseer's MathUtils.Cross).</summary>
    public static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
}
