using System.Numerics;
using XnaDemos.Demos.CarHandling;
using XnaDemos.Demos.CarHandling.Model;
using XnaDemos.Framework;

namespace XnaDemos.Tests.CarHandling;

/// <summary>Acceptance 3-5: the Box2D.NET world with the real walls and surface mask.</summary>
public class CarWorldTests
{
    private const float Dt = 1f / 60f;

    private static readonly Lazy<List<TrackPolygon>> Walls =
        new(() => TrackCollisionXml.Parse(TrackCollisionXmlTests.XmlPath, TrackCollisionXmlTests.PixelScale));

    private static readonly Lazy<TrackMask> Mask =
        new(() => new TrackMask(new StbImages(AppContext.BaseDirectory).LoadPixels("CarPhysicsFarseer/track_texture_flat")));

    private static CarWorld NewWorld() => new(Walls.Value, Mask.Value);

    private static readonly CarInput FullThrottle = new(Throttle: 1f, Brake: 0f, Steering: 0f, Clutch: 1f, ShiftUp: false, ShiftDown: false, Reverse: false);
    /// <summary>What no keys and a pad at rest give (Game1.cs:462: clutch 1 - 0).</summary>
    private static readonly CarInput NoThrottle = FullThrottle with { Throttle = 0f };

    [Fact]
    public void WorldHasEveryWallAndStartsAtTheOriginalPosition()
    {
        using var world = NewWorld();
        Assert.Equal(167, world.PolygonCount);
        Assert.Equal(167, world.WallCount);
        Vector2 start = new Vector2(230f, 800f) * CarModel.MetresPerPixel; // Game1.cs:380, Car.cs:192
        Assert.True(Vector2.Distance(start, world.Body.Position) < 1e-4f, $"start {world.Body.Position}");
        Assert.Equal(-MathF.PI / 2f, world.Body.Rotation, 1e-5f); // Config.cs:37
        Assert.Equal(Vector2.Zero, world.Body.LinearVelocity);
    }

    [Fact]
    public void CarDrivenIntoTheLeftWallStaysOnTheTrackSideAndRebounds()
    {
        using var world = NewWorld();
        // Left outer wall polygons end at quarter-size x 12.875 (track_collision_quarter_size.xml,
        // e.g. the polygon at y 192-256), i.e. 12.875 * 4 track px.
        float wallX = 12.875f * TrackCollisionXml.QuarterSizeFactor * CarModel.MetresPerPixel;
        float y = 800f * CarModel.MetresPerPixel;
        // Facing -X (rotation pi), nose 2.5 m from the wall, at 20 m/s toward it.
        float startX = wallX + CarModel.BoxLength / 2f + 2.5f;
        world.ResetCar(new Vector2(startX, y), MathF.PI, new Vector2(-20f, 0f));

        bool rebounded = false;
        float minX = float.MaxValue;
        for (int i = 0; i < 180; i++) // 3 s at 60 Hz
        {
            world.Step(Dt, FullThrottle);
            float x = world.Body.Position.X;
            minX = MathF.Min(minX, x);
            Assert.True(x > wallX, $"step {i}: car centre x {x} crossed the wall face {wallX}");
            if (world.Body.LinearVelocity.X > 0f) rebounded = true;
        }
        Assert.True(minX < startX - 1f, $"the car never got near the wall (closest centre x {minX}, start {startX})");
        Assert.True(rebounded, "the car never moved away from the wall (velocity.X never > 0)");
    }

    [Fact]
    public void FullThrottleFromRestDrivesForwardAndCoastingSlows()
    {
        using var world = NewWorld();
        Vector2 start = world.Body.Position;
        float heading = world.Body.Rotation;
        Vector2 forward = new(MathF.Cos(heading), MathF.Sin(heading));
        Vector2 right = new(-forward.Y, forward.X);

        for (int i = 0; i < 180; i++) world.Step(Dt, FullThrottle); // 3 s

        Vector2 moved = world.Body.Position - start;
        float along = Vector2.Dot(moved, forward);
        float side = MathF.Abs(Vector2.Dot(moved, right));
        Assert.True(along > 1f, $"moved {moved}: {along} m along the heading");
        Assert.True(along > side, $"moved {moved}: {along} m along vs {side} m sideways");

        float speedBefore = world.Body.LinearVelocity.Length();
        for (int i = 0; i < 120; i++) world.Step(Dt, NoThrottle); // 2 s
        float speedAfter = world.Body.LinearVelocity.Length();
        Assert.True(speedAfter < speedBefore, $"speed {speedBefore} m/s before coasting, {speedAfter} m/s after");
    }

    [Fact]
    public void SameScriptedInputGivesTheSameFinalState()
    {
        static (Vector2 Position, float Rotation) Run()
        {
            using var world = NewWorld();
            for (int i = 0; i < 300; i++)
            {
                float steer = (i / 30) % 2 == 0 ? 0.6f : -0.6f;
                world.Step(Dt, FullThrottle with { Steering = steer });
            }
            return (world.Body.Position, world.Body.Rotation);
        }

        var a = Run();
        var b = Run();
        Assert.Equal(a.Position.X, b.Position.X);
        Assert.Equal(a.Position.Y, b.Position.Y);
        Assert.Equal(a.Rotation, b.Rotation);
    }

    [Fact]
    public void StepFeedsTheMaskIntoTheWheelSurfaces()
    {
        using var world = NewWorld();
        BodyState before = world.Body;
        world.Step(Dt, NoThrottle);
        var expected = new short[4];
        // The surfaces are read from the body before the step (Car.cs:206 before world.Step).
        Mask.Value.SurfaceUnderTyres(before.Position / CarModel.MetresPerPixel, before.Rotation, expected);
        Assert.Equal(expected, world.Model.WheelSurface);
    }

    [Fact]
    public void WorldsCanBeMadeAndDisposedManyTimes()
    {
        // Box2D.NET holds at most 128 worlds; disposing frees the slot.
        for (int i = 0; i < 140; i++)
        {
            var world = new CarWorld(Array.Empty<TrackPolygon>(), null);
            world.Dispose();
            world.Dispose(); // twice is harmless
        }
    }
}
