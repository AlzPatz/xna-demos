using System.Numerics;

namespace XnaDemos.Demos.GrappleGranny;

/// <summary>Granny's flight states (legacy GlobalVariables.cs:15).</summary>
internal enum GrannyState
{
    Freefall,
    Grapple,
    Glide,
    Parachute,
}

/// <summary>
/// Granny: a ball of radius 9 tested against the level mask at 360 points round her edge
/// (legacy Granny.cs). Grapple uses the Verlet rope; the other states use F=ma with gravity.
/// dt replaces gameTime.ElapsedGameTime.TotalSeconds.
/// </summary>
internal sealed class Granny
{
    public const float DistanceScaler = 25.0f;                 // legacy GlobalVariables.cs:17 (one pixel is 1/25 m)
    public const float Gravity = 9.81f;                        // legacy GlobalVariables.cs:26
    public const float CoefficientOfTangentialFriction = 0.1f; // legacy GlobalVariables.cs:28

    public const int NumEdgePieces = 360;                      // legacy Granny.cs:24
    public const float Radius = 9.0f;                          // legacy Granny.cs:51
    public const float Width = 2.0f * (Radius + 1.0f);         // legacy Granny.cs:53
    public const float Height = 2.0f * (Radius + 1.0f);        // legacy Granny.cs:54
    public const float MaxSpeed = 50.0f;                       // legacy Granny.cs:33
    public const float Restitution = 0.7f;                     // legacy Granny.cs:144,148,390,400
    public const float GlideDamping = 0.1f;                    // legacy Granny.cs:270
    public const float ParachuteDamping = 0.1f;                // legacy Granny.cs:274
    public const float SlowFallGravityFactor = 0.2f;           // legacy Granny.cs:271,275

    /// <summary>
    /// Safeguard (not in the original): each push-out do/while (legacy Granny.cs:208-234, 407-430)
    /// stops after this many 1-px steps. The original has no cap and can loop forever if Granny is
    /// embedded; 2000 px is far more than any escape on an 800x480 screen needs.
    /// </summary>
    public const int PushOutCap = 2000;

    /// <summary>Edge sample offsets, computed as legacy Granny.cs:57-63.</summary>
    public static readonly Vector2[] EdgePointVectors = BuildEdges();

    public GrannyState State = GrannyState.Freefall;

    public Vector2 Position;
    public Vector2 PositionLast;
    public Vector2 PositionTemp;
    public Vector2 Velocity;

    public GrapplingHook? Grapple;
    public bool IsGrappling;

    public bool Alive = true;
    public bool ReachedEndOfLevel;

    public Granny(float startX, float startY)
    {
        Position = new Vector2(startX, startY);
        Velocity = Vector2.Zero;
        // As the original, PositionLast starts at (0,0) until the first Update.
    }

    private static Vector2[] BuildEdges()
    {
        var angles = new float[NumEdgePieces];
        var edges = new Vector2[NumEdgePieces];
        for (int i = 0; i < NumEdgePieces; i++)
        {
            angles[i] = ((2.0f * (float)Math.PI) / (1.0f * NumEdgePieces)) * i;
            edges[i] = new Vector2((float)(Math.Cos(angles[i]) * Radius), (float)(Math.Sin(angles[i]) * Radius));
        }
        return edges;
    }

    /// <summary>
    /// Fires a new rope at <paramref name="target"/> (legacy Game1.cs:358-369 / 434-445). On success
    /// Granny jumps to the rope's last point and keeps her motion; on failure nothing changes (the
    /// failed hook is not kept, so a later Grapple state never uses a rope with no segments).
    /// </summary>
    public bool TryStartGrapple(Vector2 target, LevelMask mask, bool followCamera)
    {
        Vector2 grannyMove = Position - PositionLast;
        var hook = new GrapplingHook(Position, PositionLast, target, mask, followCamera);
        if (hook.Failed) return false;
        Grapple = hook;
        Position = hook.Segments[hook.NumSegments - 1].PositionCurrent;
        PositionLast = Position - grannyMove;
        return true;
    }

    /// <summary>One step (legacy Granny.cs:66-435).</summary>
    public void Update(float dt, LevelMask mask)
    {
        PositionTemp = Position;

        if (State == GrannyState.Grapple)
        {
            var grapple = Grapple ?? throw new InvalidOperationException("Grapple state without a rope.");

            if (grapple.PullsIn) grapple.PullIn(dt);
            grapple.VerletIntegrationStep(dt);

            var end = grapple.Segments[grapple.NumSegments - 1];
            Vector2 collisionvector = Vector2.Zero;
            Vector2 collisionvectoryellow = Vector2.Zero;

            SampleEdges(end.PositionCurrent, mask, ref collisionvector, ref collisionvectoryellow);

            // If collision, do a bounce (legacy Granny.cs:140-237).
            if (collisionvector != Vector2.Zero)
            {
                collisionvector = Vector2.Normalize(collisionvector);
                Vector2 v = end.PositionCurrent - end.PositionLast;
                end.PositionCurrent = end.PositionLast - (collisionvector * (Restitution * Vector2.Dot(collisionvector, v)));
                if (collisionvectoryellow != Vector2.Zero)
                {
                    collisionvectoryellow = Vector2.Normalize(collisionvectoryellow);
                    end.PositionCurrent -= Restitution * collisionvectoryellow * Vector2.Dot(collisionvectoryellow, v);
                }

                collisionvector = Vector2.Zero;
                collisionvectoryellow = Vector2.Zero;

                SampleEdges(end.PositionCurrent, mask, ref collisionvector, ref collisionvectoryellow);

                if (collisionvector != Vector2.Zero)
                {
                    collisionvector = Vector2.Normalize(collisionvector);
                    bool escape;
                    int steps = 0;
                    do
                    {
                        escape = true;
                        for (int i = 0; i < NumEdgePieces; i++)
                        {
                            Vector2 pos = end.PositionCurrent + EdgePointVectors[i];
                            int x = (int)pos.X;
                            int y = (int)pos.Y;
                            if (LevelMask.IsOffScreen(x, y)) escape = false;
                            else if (!mask.IsClear(x, y)) escape = false;
                        }
                        if (!escape)
                        {
                            end.PositionCurrent -= collisionvector;
                            end.PositionLast -= collisionvector;
                        }
                        steps++;
                    } while (!escape && steps < PushOutCap);
                }
            }

            grapple.SatisfyConstraints(mask);

            // Keep position and velocity current in case Granny drops back to normal physics.
            Position = end.PositionCurrent;
            Velocity = (end.PositionCurrent - end.PositionLast) / (dt * DistanceScaler);
        }
        else
        {
            // Normal F=ma handling.
            float speed = Velocity.Length();

            if (speed > MaxSpeed)
            {
                float highspeed = speed;
                speed = MaxSpeed;
                Velocity = Velocity * (speed / highspeed);
            }

            switch (State)
            {
                case GrannyState.Freefall:
                    Velocity.Y += Gravity * dt;
                    break;
                case GrannyState.Glide:
                    Velocity.Y -= GlideDamping * Velocity.Y;
                    Velocity.Y += SlowFallGravityFactor * Gravity * dt;
                    break;
                case GrannyState.Parachute:
                    Velocity -= ParachuteDamping * Velocity;
                    Velocity.Y += SlowFallGravityFactor * Gravity * dt;
                    break;
            }

            Vector2 initalvelocity = Velocity;

            // Sub-step when moving more than a diameter (legacy Granny.cs:283).
            if (speed <= 2.0f * Radius)
            {
                Position += Velocity * DistanceScaler * dt;
            }
            else
            {
                int iterations = (int)speed;
                Vector2 velocityUnit = Vector2.Normalize(Velocity);
                Vector2 distancetravelled = Vector2.Zero;

                bool hit = false;
                for (int i = 0; i < iterations + 1; i++)
                {
                    distancetravelled += velocityUnit;
                    if (i == iterations)
                    {
                        // Legacy quirk kept as is (Granny.cs:302): the last sub-step adds the raw
                        // velocity minus the unit steps, not velocity * DistanceScaler * dt.
                        Position += Velocity - distancetravelled;
                    }
                    else
                    {
                        Position += velocityUnit * DistanceScaler * dt;
                    }

                    for (int j = 0; j < NumEdgePieces; j++)
                    {
                        Vector2 pos = Position + EdgePointVectors[j];
                        int x = (int)pos.X;
                        int y = (int)pos.Y;
                        if (LevelMask.IsOffScreen(x, y))
                        {
                            // Off screen: not a hit here.
                        }
                        else if (!mask.IsClear(x, y))
                        {
                            hit = true;
                        }
                    }

                    if (hit) break;
                }
            }

            Vector2 collisionvector = Vector2.Zero;
            Vector2 collisionvectoryellow = Vector2.Zero;

            SampleEdges(Position, mask, ref collisionvector, ref collisionvectoryellow);

            if (collisionvector != Vector2.Zero)
            {
                collisionvector = Vector2.Normalize(collisionvector);
                Velocity -= collisionvector * (Vector2.Dot(collisionvector, Velocity) + (Restitution * Vector2.Dot(collisionvector, Velocity)));

                // Legacy quirk kept as is (Granny.cs:393): the "rotated" unit is (cy, cx), a
                // reflection about the diagonal rather than a 90 degree rotation.
                Vector2 rotatedunit = new Vector2(collisionvector.Y, collisionvector.X);
                Velocity -= rotatedunit * CoefficientOfTangentialFriction * Vector2.Dot(rotatedunit, Velocity);
            }

            if (collisionvectoryellow != Vector2.Zero)
            {
                collisionvectoryellow = Vector2.Normalize(collisionvectoryellow);
                Velocity -= Restitution * collisionvectoryellow * Vector2.Dot(collisionvectoryellow, initalvelocity);
            }

            // Make sure we are not still stuck in the wall (legacy Granny.cs:405-431).
            if (collisionvector != Vector2.Zero)
            {
                bool escape;
                int steps = 0;
                do
                {
                    escape = true;
                    for (int i = 0; i < NumEdgePieces; i++)
                    {
                        Vector2 pos = Position + EdgePointVectors[i];
                        int x = (int)pos.X;
                        int y = (int)pos.Y;
                        if (LevelMask.IsOffScreen(x, y))
                        {
                        }
                        else if (!mask.IsClear(x, y))
                        {
                            escape = false;
                        }
                    }
                    if (!escape) Position -= collisionvector;
                    steps++;
                } while (!escape && steps < PushOutCap);
            }
        }

        PositionLast = PositionTemp;
    }

    /// <summary>
    /// The edge loop repeated in the original (legacy Granny.cs:90-137, 156-203, 338-385): off-screen
    /// or red kills, green completes, grey/blue add to the collision vector, yellow to both.
    /// </summary>
    private void SampleEdges(Vector2 centre, LevelMask mask, ref Vector2 collisionvector, ref Vector2 collisionvectoryellow)
    {
        for (int i = 0; i < NumEdgePieces; i++)
        {
            Vector2 pos = centre + EdgePointVectors[i];
            int x = (int)pos.X;
            int y = (int)pos.Y;

            if (LevelMask.IsOffScreen(x, y))
            {
                Alive = false;
                continue;
            }

            switch (mask.Classify(x, y))
            {
                case MaskClass.Solid:
                    collisionvector += EdgePointVectors[i];
                    break;
                case MaskClass.Bouncy:
                    collisionvector += EdgePointVectors[i];
                    collisionvectoryellow += EdgePointVectors[i];
                    break;
                case MaskClass.Goal:
                    ReachedEndOfLevel = true;
                    break;
                case MaskClass.Kill:
                    Alive = false;
                    break;
            }
        }
    }
}
