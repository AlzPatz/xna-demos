using System.Numerics;

namespace XnaDemos.Demos.GrappleGranny;

/// <summary>One Verlet point of the rope (legacy GrapplingHook.cs:211-230).</summary>
internal sealed class Segment
{
    public Vector2 PositionTemp;
    public Vector2 PositionCurrent;
    public Vector2 PositionLast;
    public Vector2 MoveUnit;

    public void VerletIntegrationStep(float dt)
    {
        PositionTemp = PositionCurrent;

        PositionCurrent.X += PositionCurrent.X - PositionLast.X;
        // legacy GrapplingHook.cs:226: DistanceScaler * Gravity * dt * dt, in double as the original.
        PositionCurrent.Y += PositionCurrent.Y - PositionLast.Y
                             + (float)(Granny.DistanceScaler * Granny.Gravity * (double)dt * (double)dt);

        PositionLast = PositionTemp;
    }
}

/// <summary>
/// The grappling rope (legacy GrapplingHook.cs:9-209): fired instantly along a straight line to the
/// first grappleable pixel, then simulated as a Verlet chain whose first point is pinned to the wall
/// and whose last point is Granny.
/// </summary>
internal sealed class GrapplingHook
{
    public const int NumConstraintRelaxationIterations = 100; // legacy GrapplingHook.cs:12
    public const float DisBetweenSegmentsMin = 2.0f;          // legacy GrapplingHook.cs:15
    public const float DisBetweenSegmentsChange = 0.0004f;    // legacy GrapplingHook.cs:16 (px per ms)
    public const float DisBetweenSegmentsDefault = 4.5f;      // legacy GrapplingHook.cs:17
    public const float MassRopeSegment = 1.0f;                // legacy GrapplingHook.cs:21
    public const float MassEnd = 10.0f;                       // legacy GrapplingHook.cs:22

    /// <summary>With the follow camera the aim is measured from the screen centre (legacy GrapplingHook.cs:44).</summary>
    public static readonly Vector2 FollowCameraCentre = new(400, 240);

    private float _disBetweenSegments;
    private float _disBetweenSegmentsSquared;

    /// <param name="grannyPosition">Granny's position.</param>
    /// <param name="grannyPositionLast">Granny's previous position (gives the rope her velocity).</param>
    /// <param name="target">The aim point in screen pixels (touch point in the original).</param>
    /// <param name="mask">The level mask.</param>
    /// <param name="followCamera">True for the NEW CONTROLS follow camera (legacy CameraType.Follow).</param>
    public GrapplingHook(Vector2 grannyPosition, Vector2 grannyPositionLast, Vector2 target, LevelMask mask, bool followCamera)
    {
        Vector2 deltaPosition = followCamera ? target - FollowCameraCentre : target - grannyPosition; // legacy GrapplingHook.cs:41-44

        // Safeguard (not in the original): a zero aim would normalise to NaN and the march below
        // would never leave the screen ((int)NaN is 0 on .NET 9+), so it counts as a failed grapple.
        if (deltaPosition == Vector2.Zero)
        {
            Failed = true;
            return;
        }

        Vector2 deltaPositionUnit = Vector2.Normalize(deltaPosition);

        Vector2 pos = grannyPosition;
        Vector2 lastPositionChange = grannyPosition - grannyPositionLast;

        // March one pixel at a time to the first grappleable pixel; off-screen fails (legacy GrapplingHook.cs:52-84).
        bool finish = false;
        do
        {
            int x = (int)pos.X;
            int y = (int)pos.Y;
            if (LevelMask.IsOffScreen(x, y))
            {
                Failed = true;
                finish = true;
            }
            else if (LevelMask.IsGrappleable(mask.At(x, y)))
            {
                finish = true;
                AttachPoint = pos;

                float length = (pos - grannyPosition).Length();
                NumSegments = (int)(length / DisBetweenSegmentsDefault);
                // Safeguard (not in the original): a rope shorter than one segment would leave zero
                // segments and the original would index segments[-1]; count it as a failed grapple.
                if (NumSegments < 1)
                {
                    NumSegments = 0;
                    Failed = true;
                    break;
                }
                _disBetweenSegments = length / (1.0f * NumSegments);

                Segments = new Segment[NumSegments];
                for (int i = 0; i < NumSegments; i++)
                {
                    var s = new Segment();
                    s.PositionCurrent = AttachPoint - (i * deltaPositionUnit * _disBetweenSegments);
                    s.PositionLast = s.PositionCurrent - lastPositionChange;
                    Segments[i] = s;
                }
            }
            else
            {
                pos += deltaPositionUnit;
            }
        } while (!finish);

        if (!Failed) _disBetweenSegmentsSquared = _disBetweenSegments * _disBetweenSegments;
    }

    public int NumSegments { get; }
    public Segment[] Segments { get; } = Array.Empty<Segment>();
    public bool Failed { get; }
    public Vector2 AttachPoint { get; }

    /// <summary>The current rest length between neighbouring segments (legacy disBetweenSegments).</summary>
    public float RestLength => _disBetweenSegments;

    /// <summary>The rope reels in while grappling (legacy GrapplingHook.cs:26).</summary>
    public bool PullsIn = true;

    /// <summary>Shortens the rest length by 0.0004 px per ms down to 2 px (legacy GrapplingHook.cs:89-94).</summary>
    public void PullIn(float dt)
    {
        _disBetweenSegments -= DisBetweenSegmentsChange * (dt * 1000f); // legacy GrapplingHook.cs:91 (TotalMilliseconds)
        if (_disBetweenSegments < DisBetweenSegmentsMin) _disBetweenSegments = DisBetweenSegmentsMin;
        _disBetweenSegmentsSquared = _disBetweenSegments * _disBetweenSegments;
    }

    public void VerletIntegrationStep(float dt)
    {
        for (int i = 0; i < NumSegments; i++)
            Segments[i].VerletIntegrationStep(dt);
    }

    /// <summary>Distance constraints and wall push-out, relaxed 100 times (legacy GrapplingHook.cs:104-208).</summary>
    public void SatisfyConstraints(LevelMask mask)
    {
        float distancesquared;
        float xdiff;
        float ydiff;
        float distance;
        float fraction;
        float unitx;
        float unity;
        float distancetocorrect;

        for (int j = 0; j < NumConstraintRelaxationIterations; j++)
        {
            // The top particle stays on the wall.
            Segments[0].PositionCurrent = AttachPoint;

            // Segments may not get further apart than the rest length; correct from the top down.
            for (int i = 1; i < NumSegments; i++)
            {
                xdiff = Segments[i].PositionCurrent.X - Segments[i - 1].PositionCurrent.X;
                ydiff = Segments[i].PositionCurrent.Y - Segments[i - 1].PositionCurrent.Y;
                distancesquared = (xdiff * xdiff) + (ydiff * ydiff);
                if (distancesquared > _disBetweenSegmentsSquared)
                {
                    distance = (float)Math.Sqrt((double)distancesquared);
                    unitx = xdiff / distance;
                    unity = ydiff / distance;
                    distancetocorrect = distance - _disBetweenSegments;

                    if (i < NumSegments - 1)
                    {
                        Segments[i].PositionCurrent.X -= 0.5f * distancetocorrect * unitx;
                        Segments[i].PositionCurrent.Y -= 0.5f * distancetocorrect * unity;

                        Segments[i - 1].PositionCurrent.X += 0.5f * distancetocorrect * unitx;
                        Segments[i - 1].PositionCurrent.Y += 0.5f * distancetocorrect * unity;
                    }
                    else
                    {
                        fraction = MassRopeSegment / (MassEnd + MassRopeSegment);
                        Segments[i].PositionCurrent.X -= fraction * distancetocorrect * unitx;
                        Segments[i].PositionCurrent.Y -= fraction * distancetocorrect * unity;

                        fraction = MassEnd / (MassEnd + MassRopeSegment);
                        Segments[i - 1].PositionCurrent.X += fraction * distancetocorrect * unitx;
                        Segments[i - 1].PositionCurrent.Y += fraction * distancetocorrect * unity;
                    }
                }
            }

            // Push rope segments out of walls (all but the first and the last, Granny, whose
            // collision is done before this). The march always ends: it moves in a straight line
            // until a clear pixel or the screen edge.
            for (int i = 1; i < NumSegments - 1; i++)
            {
                var s = Segments[i];
                if ((int)s.PositionCurrent.X >= 0 && (int)s.PositionCurrent.X < 800 && (int)s.PositionCurrent.Y >= 0 && (int)s.PositionCurrent.Y < 480)
                {
                    if (!mask.IsClear((int)s.PositionCurrent.X, (int)s.PositionCurrent.Y))
                    {
                        s.MoveUnit = s.PositionCurrent - s.PositionLast;
                        bool finish = false;
                        if (s.MoveUnit != Vector2.Zero)
                        {
                            s.MoveUnit = Vector2.Normalize(s.MoveUnit);
                            do
                            {
                                s.PositionCurrent -= s.MoveUnit;
                                if ((int)s.PositionCurrent.X >= 0 && (int)s.PositionCurrent.X < 800 && (int)s.PositionCurrent.Y >= 0 && (int)s.PositionCurrent.Y < 480)
                                {
                                    if (mask.IsClear((int)s.PositionCurrent.X, (int)s.PositionCurrent.Y))
                                        finish = true;
                                }
                                else
                                {
                                    s.PositionCurrent = s.PositionLast;
                                    finish = true;
                                }
                            } while (!finish);
                        }
                    }
                }
            }

            Segments[0].PositionCurrent = AttachPoint;
        }
    }
}
