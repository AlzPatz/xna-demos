using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.GoodOleGolf;

/// <summary>
/// The ball: a line-by-line port of GolfBall.cs:43-261
/// (legacy/GoodOleGolf/GoodOleGolf/GoodOleGolf/). Velocity is in metres per second and is turned
/// into pixels with <see cref="DistanceScaler"/>; collision tests 360 points on the rim against
/// the level picture. The wind was a static global (GlobalVariables.WindAcceleration) and is a
/// parameter here.
///
/// Port guards (behaviour inside normal play is unchanged):
/// 1. Non-finite velocity guard: a NaN/infinite velocity (e.g. from normalising a zero vector) is
///    treated as zero at the start of Update, so the ball stays put instead of vanishing.
/// 2. Back-out cap: the original back-out loop (GolfBall.cs:206-229) had no exit if the ball could
///    never get clear; here it stops after <see cref="BackOutIterationCap"/> steps.
/// </summary>
public sealed class GolfBall
{
    /// <summary>Pixels per metre. GlobalVariables.cs:20.</summary>
    public const float DistanceScaler = 40.0f;
    /// <summary>m/s^2. GlobalVariables.cs:30.</summary>
    public const float Gravity = 9.81f;
    /// <summary>Wind is +/- this, on X. GlobalVariables.cs:31.</summary>
    public const float MaxWind = 1.0f;
    /// <summary>GlobalVariables.cs:33.</summary>
    public const float CoefficientOfTangentialFriction = 0.4f;
    /// <summary>Restitution part of the bounce. GlobalVariables.cs:34.</summary>
    public const float VerticalDamping = 0.6f;
    /// <summary>px per step; less than this counts as at rest. GlobalVariables.cs:38.</summary>
    public const float MinimumDistanceTravel = 1.0f;

    /// <summary>Rim test points. GolfBall.cs:21.</summary>
    public const int NumEdgePieces = 360;
    /// <summary>m/s speed cap. GolfBall.cs:30.</summary>
    public const float MaxSpeed = 50.0f;
    /// <summary>ms still before the next swing. GolfBall.cs:37.</summary>
    public const float TimeAtRestBeforeNewSwing = 1000.0f;
    /// <summary>px. GolfBall.cs:54.</summary>
    public const float BallRadius = 2.0f;
    /// <summary>Drawn size 2 * (radius + 1) = 6. GolfBall.cs:56-57.</summary>
    public const float BallSize = 2.0f * (BallRadius + 1.0f);

    /// <summary>Port guard 2 (not in the original): the most back-out steps per update.</summary>
    public const int BackOutIterationCap = 100000;

    private static readonly Vector2[] EdgePointVectors = BuildEdgePoints();

    private readonly int _levelWidth;
    private readonly int _levelHeight;

    public GolfBall(float startX, float startY, int levelWidth, int levelHeight)
    {
        Position = new Vector2(startX, startY);
        Velocity = Vector2.Zero;
        _levelWidth = levelWidth;
        _levelHeight = levelHeight;
    }

    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }

    public float Radius => BallRadius;
    public float Width => BallSize;
    public float Height => BallSize;

    public bool ReachedEndOfLevel { get; set; }
    public bool HitWaterHazard { get; set; }
    public bool HasComeToRest { get; set; }
    /// <summary>ms spent moving less than a pixel per step.</summary>
    public float TimeAtRest { get; set; }
    /// <summary>Never set in the original (GolfBall.cs:38), so putting is never reached.</summary>
    public bool IsOnGreen { get; set; }

    /// <summary>Rim point i = (cos, sin)(2*PI*i/360) * radius (GolfBall.cs:60-66).</summary>
    public static Vector2 EdgePoint(int i) => EdgePointVectors[i];

    private static Vector2[] BuildEdgePoints()
    {
        var pts = new Vector2[NumEdgePieces];
        for (int i = 0; i < NumEdgePieces; i++)
        {
            float angle = ((2.0f * (float)Math.PI) / (1.0f * NumEdgePieces)) * i;
            pts[i] = new Vector2((float)(Math.Cos(angle) * BallRadius), (float)(Math.Sin(angle) * BallRadius));
        }
        return pts;
    }

    private bool OutOfBounds(int x, int y) => x < 0 || y < 0 || x > _levelWidth - 1 || y > _levelHeight - 1;

    /// <summary>One update (GolfBall.cs:69-261), dt in seconds.</summary>
    public void Update(float dt, GolfLevel level, Vector2 wind)
    {
        // Port guard 1: non-finite velocity is treated as zero.
        if (!float.IsFinite(Velocity.X) || !float.IsFinite(Velocity.Y)) Velocity = Vector2.Zero;

        Vector2 positionTemp = Position;
        Vector2 position = Position;
        Vector2 velocity = Velocity;

        // Cap the speed, measured before gravity (:78-85).
        float speed = velocity.Length();
        if (speed > MaxSpeed)
        {
            float highspeed = speed;
            speed = MaxSpeed;
            velocity = velocity * (speed / highspeed);
        }

        // Gravity and wind (:87-88).
        velocity.Y += Gravity * dt;
        velocity += wind * dt;

        if (speed <= 2.0f * BallRadius)
        {
            // One step (:93-96).
            position += velocity * DistanceScaler * dt;
        }
        else
        {
            // (int)speed + 1 unit steps with the rim test (:97-139).
            int iterations = (int)speed;
            Vector2 velocityUnit = Vector2.Normalize(velocity);
            Vector2 distancetravelled = Vector2.Zero;

            bool hit = false;
            for (int i = 0; i < iterations + 1; i++)
            {
                distancetravelled += velocityUnit;
                if (i == iterations)
                {
                    // The original's unscaled last step (:112), kept as is.
                    position += velocity - distancetravelled;
                }
                else
                {
                    position += velocityUnit * DistanceScaler * dt;
                }

                for (int j = 0; j < NumEdgePieces; j++)
                {
                    Vector2 pos = position + EdgePointVectors[j];
                    int x = (int)pos.X;
                    int y = (int)pos.Y;
                    if (OutOfBounds(x, y)) hit = true;
                    else if (GolfColours.Collides(level.PixelAt(x, y))) hit = true;
                }

                if (hit) break;
            }
        }

        // Collision vectors around the rim (:144-176). Out of bounds is a wall.
        Vector2 collisionvector = Vector2.Zero;
        Vector2 collisionvectorsand = Vector2.Zero;
        for (int i = 0; i < NumEdgePieces; i++)
        {
            Vector2 pos = position + EdgePointVectors[i];
            int x = (int)pos.X;
            int y = (int)pos.Y;

            if (OutOfBounds(x, y))
            {
                collisionvector += EdgePointVectors[i];
            }
            else
            {
                Colour colour = level.PixelAt(x, y);
                if (GolfColours.Collides(colour)) collisionvector += EdgePointVectors[i];

                if (colour == GolfColours.SandYellow) collisionvectorsand += EdgePointVectors[i];
                else if (colour == GolfColours.WaterBlue) HitWaterHazard = true;
                else if (colour == GolfColours.HoleGreen) ReachedEndOfLevel = true;
            }
        }

        if (collisionvector != Vector2.Zero)
        {
            collisionvector = Vector2.Normalize(collisionvector);
            // Bounce (:182).
            float dot = Vector2.Dot(collisionvector, velocity);
            velocity -= collisionvector * (dot + (VerticalDamping * dot));

            // Tangential friction (:185-186). The original's "rotated" unit swaps X and Y rather
            // than rotating by 90 degrees; kept as is.
            Vector2 rotatedunit = new Vector2(collisionvector.Y, collisionvector.X);
            velocity -= rotatedunit * CoefficientOfTangentialFriction * Vector2.Dot(rotatedunit, velocity);
        }

        // Back out of the wall along -n (:204-230), with port guard 2's cap.
        if (collisionvector != Vector2.Zero)
        {
            bool escape;
            int guard = 0;
            do
            {
                escape = true;
                for (int i = 0; i < NumEdgePieces; i++)
                {
                    Vector2 pos = position + EdgePointVectors[i];
                    int x = (int)pos.X;
                    int y = (int)pos.Y;
                    if (OutOfBounds(x, y)) escape = false;
                    else if (GolfColours.Collides(level.PixelAt(x, y))) escape = false;
                }
                if (!escape) position -= collisionvector;
                guard++;
            } while (!escape && guard < BackOutIterationCap);
        }

        // Sand stops the ball dead (:232-235).
        if (collisionvectorsand != Vector2.Zero) velocity = Vector2.Zero;

        Position = position;
        Velocity = velocity;

        // Rest timer (:237-259).
        float dtMs = dt * 1000f;
        Vector2 distanceT = position - positionTemp;
        if (distanceT == Vector2.Zero)
        {
            TimeAtRest += dtMs;
            if (TimeAtRest > TimeAtRestBeforeNewSwing) HasComeToRest = true;
        }
        else
        {
            float distance = distanceT.Length();
            if (distance < MinimumDistanceTravel)
            {
                TimeAtRest += dtMs;
                if (TimeAtRest > TimeAtRestBeforeNewSwing) HasComeToRest = true;
            }
            else
            {
                HasComeToRest = false;
                TimeAtRest = 0.0f;
            }
        }
    }
}
