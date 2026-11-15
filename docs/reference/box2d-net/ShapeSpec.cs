using System.Collections.ObjectModel;
using System.Numerics;

namespace Gas2D
{
    /// <summary>
    /// The geometry kinds a <see cref="ShapeSpec"/> can describe.
    /// </summary>
    public enum ShapeKind
    {
        /// <summary>A rectangle, optionally offset and rotated.</summary>
        Box,

        /// <summary>A circle, optionally offset.</summary>
        Circle,

        /// <summary>A convex polygon of 3 to 8 points.</summary>
        Polygon,

        /// <summary>A line segment between two points.</summary>
        Segment,

        /// <summary>A chain of segments, open or looped. One-sided; can't be a sensor.</summary>
        Chain,
    }

    /// <summary>
    /// One shape to add to a body. Built only through the factories, which validate their arguments.
    /// Geometry is in game units, relative to the body's origin. Set the material, sensor flag and filter with
    /// <c>with</c>, e.g. <c>ShapeSpec.Circle(20) with { IsSensor = true }</c>; the geometry can't be changed that way.
    /// </summary>
    public sealed record ShapeSpec
    {
        private static readonly ReadOnlyCollection<Vector2> NoPoints = Array.AsReadOnly(Array.Empty<Vector2>());

        private ShapeSpec(ShapeKind kind)
        {
            Kind = kind;
        }

        /// <summary>The geometry kind.</summary>
        public ShapeKind Kind { get; }

        /// <summary>Density in mass per square metre. Defaults to 1.</summary>
        public float Density { get; init; } = 1f;

        /// <summary>Friction coefficient. Defaults to 0.6.</summary>
        public float Friction { get; init; } = 0.6f;

        /// <summary>Restitution: 0 doesn't bounce, 1 bounces back fully. Defaults to 0.</summary>
        public float Bounciness { get; init; }

        /// <summary>True for a shape that reports touches but doesn't collide. Not allowed on a chain.</summary>
        public bool IsSensor { get; init; }

        /// <summary>Who this shape collides with. Defaults to <see cref="CollisionFilter.Default"/>.</summary>
        public CollisionFilter Filter { get; init; } = CollisionFilter.Default;

        /// <summary>A box's width and height; zero for other kinds.</summary>
        public Vector2 Size { get; private init; }

        /// <summary>A circle's radius; zero for other kinds.</summary>
        public float Radius { get; private init; }

        /// <summary>A box's or circle's centre relative to the body's origin.</summary>
        public Vector2 Offset { get; private init; }

        /// <summary>A box's rotation in radians relative to the body.</summary>
        public float Angle { get; private init; }

        /// <summary>The points of a polygon, segment (two points) or chain; empty for a box or circle.</summary>
        public IReadOnlyList<Vector2> Points { get; private init; } = NoPoints;

        /// <summary>True for a chain that closes back to its first point.</summary>
        public bool Loop { get; private init; }

        /// <summary>
        /// A box of <paramref name="width"/> by <paramref name="height"/>, centred on <paramref name="offset"/>
        /// and rotated by <paramref name="angle"/>.
        /// </summary>
        /// <param name="width">The full width; must be positive and finite.</param>
        /// <param name="height">The full height; must be positive and finite.</param>
        /// <param name="offset">The centre relative to the body's origin.</param>
        /// <param name="angle">The rotation in radians relative to the body.</param>
        /// <returns>The shape.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The width or height is not positive or not finite.</exception>
        public static ShapeSpec Box(float width, float height, Vector2 offset = default, float angle = 0f)
        {
            RequirePositive(width, nameof(width));
            RequirePositive(height, nameof(height));
            return new ShapeSpec(ShapeKind.Box) { Size = new Vector2(width, height), Offset = offset, Angle = angle };
        }

        /// <summary>
        /// A circle of <paramref name="radius"/> centred on <paramref name="offset"/>.
        /// </summary>
        /// <param name="radius">The radius; must be positive and finite.</param>
        /// <param name="offset">The centre relative to the body's origin.</param>
        /// <returns>The shape.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The radius is not positive or not finite.</exception>
        public static ShapeSpec Circle(float radius, Vector2 offset = default)
        {
            RequirePositive(radius, nameof(radius));
            return new ShapeSpec(ShapeKind.Circle) { Radius = radius, Offset = offset };
        }

        /// <summary>
        /// A convex polygon around 3 to 8 points. Whether the points make a hull is checked when the shape is added.
        /// </summary>
        /// <param name="points">The points, relative to the body's origin.</param>
        /// <returns>The shape.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="points"/> is null.</exception>
        /// <exception cref="ArgumentException">There are fewer than 3 or more than 8 points.</exception>
        public static ShapeSpec Polygon(IReadOnlyList<Vector2> points)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Count < 3 || points.Count > 8)
            {
                throw new ArgumentException($"A polygon needs 3 to 8 points, not {points.Count}.", nameof(points));
            }

            return new ShapeSpec(ShapeKind.Polygon) { Points = Copy(points) };
        }

        /// <summary>
        /// A line segment from <paramref name="a"/> to <paramref name="b"/>.
        /// </summary>
        /// <param name="a">The first end, relative to the body's origin.</param>
        /// <param name="b">The second end, relative to the body's origin.</param>
        /// <returns>The shape.</returns>
        /// <exception cref="ArgumentException"><paramref name="a"/> equals <paramref name="b"/>.</exception>
        public static ShapeSpec Segment(Vector2 a, Vector2 b)
        {
            if (a == b)
            {
                throw new ArgumentException("A segment's ends must differ.", nameof(b));
            }

            return new ShapeSpec(ShapeKind.Segment) { Points = Array.AsReadOnly(new[] { a, b }) };
        }

        /// <summary>
        /// A chain of segments through <paramref name="points"/>. An open chain's first and last points only guide
        /// the ends; the segments between the inner points collide.
        /// A chain is one-sided: it is solid on the right of the point order. With Y up, list a floor's points
        /// right to left; a counter-clockwise loop is solid from the outside.
        /// </summary>
        /// <param name="points">The points, relative to the body's origin.</param>
        /// <param name="loop">True to close the chain back to its first point.</param>
        /// <returns>The shape.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="points"/> is null.</exception>
        /// <exception cref="ArgumentException">An open chain has fewer than 4 points or a loop has fewer than 3.</exception>
        public static ShapeSpec Chain(IReadOnlyList<Vector2> points, bool loop)
        {
            ArgumentNullException.ThrowIfNull(points);
            int minimum = loop ? 3 : 4;
            if (points.Count < minimum)
            {
                throw new ArgumentException(
                    $"A{(loop ? " looped" : "n open")} chain needs at least {minimum} points, not {points.Count}.",
                    nameof(points));
            }

            return new ShapeSpec(ShapeKind.Chain) { Points = Copy(points), Loop = loop };
        }

        /// <summary>
        /// A copy with every length (size, radius, offset, points) multiplied by <paramref name="factor"/>.
        /// Used to hand a backend its geometry in metres; not re-validated.
        /// </summary>
        internal ShapeSpec Scaled(float factor)
        {
            var points = new Vector2[Points.Count];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = Points[i] * factor;
            }

            return new ShapeSpec(Kind)
            {
                Density = Density,
                Friction = Friction,
                Bounciness = Bounciness,
                IsSensor = IsSensor,
                Filter = Filter,
                Size = Size * factor,
                Radius = Radius * factor,
                Offset = Offset * factor,
                Angle = Angle,
                Points = points.Length == 0 ? NoPoints : Array.AsReadOnly(points),
                Loop = Loop,
            };
        }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || !float.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
            }
        }

        private static ReadOnlyCollection<Vector2> Copy(IReadOnlyList<Vector2> points)
        {
            var copy = new Vector2[points.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = points[i];
            }

            return Array.AsReadOnly(copy);
        }
    }
}
