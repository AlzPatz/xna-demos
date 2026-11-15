namespace XnaDemos.Demos.Toys.VerletRope;

/// <summary>
/// One rope node (legacy Rope.cs:134-160): current and last positions for Verlet integration.
/// </summary>
internal sealed class Segment
{
    /// <summary>Downward pull in px/s^2. legacy Rope.cs:137</summary>
    public const float Gravity = 75.0f;

    public float XCurrent;
    public float YCurrent;
    public float XLast;
    public float YLast;

    /// <summary>legacy Rope.cs:149-159: x carries its velocity; y adds gravity * dt * dt.</summary>
    public void VerletIntegrationStep(float dt)
    {
        float xTemp = XCurrent;
        float yTemp = YCurrent;

        XCurrent += XCurrent - XLast;
        XLast = xTemp;

        // The original multiplied in double (TimeSpan.TotalSeconds), then cast to float.
        YCurrent += YCurrent - YLast + (float)(Gravity * (double)dt * dt);
        YLast = yTemp;
    }
}

/// <summary>
/// Port of legacy/VerletRope/Verlet Integration Test - Rope/Verlet Integration Test - Rope/Rope.cs:
/// a chain of point masses joined by one-sided distance constraints, pinned at the top.
/// </summary>
internal sealed class Rope
{
    /// <summary>legacy Rope.cs:11</summary>
    public const int NumSegments = 50;
    /// <summary>legacy Rope.cs:12</summary>
    public const int NumConstraintRelaxationIterations = 100;
    /// <summary>legacy Rope.cs:14</summary>
    public const int NumVerletSteps = 2;
    /// <summary>legacy Rope.cs:16</summary>
    public const float DisBetweenSegments = 4.5f;
    /// <summary>legacy Rope.cs:19</summary>
    public const float MassRopeSegment = 1.0f;
    /// <summary>legacy Rope.cs:20</summary>
    public const float MassEnd = 7.0f;
    /// <summary>Pin of the top node. legacy Rope.cs:62-63 (and :128-129)</summary>
    public const float PinX = 240.0f;
    public const float PinY = 400.0f;

    /// <summary>
    /// legacy Rope.cs:17, 48. Note the original only sets this AFTER the six constructor passes,
    /// so during them it is 0 and every segment is pulled or pushed to exactly the rest length.
    /// </summary>
    private float _disBetweenSegmentsSquared;

    public Segment[] Segments { get; } = new Segment[NumSegments];

    public Segment End => Segments[NumSegments - 1];

    public Rope()
    {
        // Set up a rope dangling down and to the left. legacy Rope.cs:28-33
        for (int i = 0; i < NumSegments; i++)
        {
            Segments[i] = new Segment
            {
                XCurrent = 240.0f - (i * 2.0f),  // legacy Rope.cs:31
                YCurrent = 400.0f + (i * 3.0f),  // legacy Rope.cs:32
            };
        }

        // legacy Rope.cs:35-40
        for (int k = 0; k < 6; k++) SatisfyConstraints();

        // legacy Rope.cs:42-46
        for (int i = 0; i < NumSegments; i++)
        {
            Segments[i].XLast = Segments[i].XCurrent;
            Segments[i].YLast = Segments[i].YCurrent;
        }

        _disBetweenSegmentsSquared = DisBetweenSegments * DisBetweenSegments; // legacy Rope.cs:48
    }

    /// <summary>legacy Rope.cs:51-57</summary>
    public void VerletIntegrationStep(float dt)
    {
        for (int i = 0; i < NumSegments; i++) Segments[i].VerletIntegrationStep(dt);
    }

    /// <summary>legacy Rope.cs:59-131</summary>
    public void SatisfyConstraints()
    {
        // The top particle stays fixed. legacy Rope.cs:62-63
        Segments[0].XCurrent = PinX;
        Segments[0].YCurrent = PinY;

        for (int j = 0; j < NumConstraintRelaxationIterations; j++)
        {
            for (int i = 1; i < NumSegments; i++)
            {
                float xdiff = Segments[i].XCurrent - Segments[i - 1].XCurrent;
                float ydiff = Segments[i].YCurrent - Segments[i - 1].YCurrent;
                float distancesquared = (xdiff * xdiff) + (ydiff * ydiff);
                // One-sided: only a stretched segment is corrected. legacy Rope.cs:81
                if (distancesquared > _disBetweenSegmentsSquared)
                {
                    float distance = (float)Math.Sqrt((double)distancesquared);
                    float unitx = xdiff / distance;
                    float unity = ydiff / distance;
                    float distancetocorrect = distance - DisBetweenSegments;

                    if (i < NumSegments - 1)
                    {
                        // Inner segment: both ends move half. legacy Rope.cs:106-113
                        Segments[i].XCurrent -= 0.5f * distancetocorrect * unitx;
                        Segments[i].YCurrent -= 0.5f * distancetocorrect * unity;

                        Segments[i - 1].XCurrent += 0.5f * distancetocorrect * unitx;
                        Segments[i - 1].YCurrent += 0.5f * distancetocorrect * unity;
                    }
                    else
                    {
                        // Last segment: mass-weighted. legacy Rope.cs:114-123
                        float fraction = MassRopeSegment / (MassEnd + MassRopeSegment);
                        Segments[i].XCurrent -= fraction * distancetocorrect * unitx;
                        Segments[i].YCurrent -= fraction * distancetocorrect * unity;

                        fraction = MassEnd / (MassEnd + MassRopeSegment);
                        Segments[i - 1].XCurrent += fraction * distancetocorrect * unitx;
                        Segments[i - 1].YCurrent += fraction * distancetocorrect * unity;
                    }
                }
            }

            // Re-pin after each pass. legacy Rope.cs:128-129
            Segments[0].XCurrent = PinX;
            Segments[0].YCurrent = PinY;
        }
    }
}
