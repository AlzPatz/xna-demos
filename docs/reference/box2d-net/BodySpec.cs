using System.Numerics;

namespace Gas2D
{
    /// <summary>
    /// How to make a body. Units: game units, radians, game units per second.
    /// </summary>
    public sealed record BodySpec
    {
        /// <summary>How the body moves. Defaults to <see cref="BodyKind.Dynamic"/>.</summary>
        public BodyKind Kind { get; init; } = BodyKind.Dynamic;

        /// <summary>The body's starting position in game units.</summary>
        public Vector2 Position { get; init; }

        /// <summary>The body's starting angle in radians.</summary>
        public float Angle { get; init; }

        /// <summary>The body's starting velocity in game units per second.</summary>
        public Vector2 Velocity { get; init; }

        /// <summary>The body's starting angular velocity in radians per second.</summary>
        public float AngularVelocity { get; init; }

        /// <summary>Linear damping; 0 means none.</summary>
        public float LinearDamping { get; init; }

        /// <summary>Angular damping; 0 means none.</summary>
        public float AngularDamping { get; init; }

        /// <summary>How strongly gravity acts on this body. Defaults to 1.</summary>
        public float GravityScale { get; init; } = 1f;

        /// <summary>True to stop the body rotating.</summary>
        public bool FixedRotation { get; init; }

        /// <summary>True for continuous collision against other moving bodies, for small fast bodies.</summary>
        public bool IsBullet { get; init; }

        /// <summary>An owner object handed back by <see cref="PhysicsWorld.GetOwner"/>; gas2d never looks inside it.</summary>
        public object? Owner { get; init; }
    }
}
