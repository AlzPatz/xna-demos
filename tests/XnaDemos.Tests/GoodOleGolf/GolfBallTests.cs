using System.Numerics;
using XnaDemos.Demos.GoodOleGolf;
using XnaDemos.Framework;

namespace XnaDemos.Tests.GoodOleGolf;

public class GolfBallTests
{
    private const float Dt = 1f / 60f;

    internal static GolfLevel LoadLevel(int i) => GolfLevel.Load(new StbImages(AppContext.BaseDirectory), i);

    /// <summary>
    /// The first pixel of <paramref name="colour"/> (row by row, level by level) at least 4 px from
    /// every edge, found in the real level images at test time.
    /// </summary>
    internal static (int Level, int X, int Y) FindPixel(Colour colour)
    {
        for (int l = 0; l < 4; l++)
        {
            var level = LoadLevel(l);
            for (int y = 4; y < level.Height - 4; y++)
                for (int x = 4; x < level.Width - 4; x++)
                    if (level.PixelAt(x, y) == colour) return (l, x, y);
        }
        Assert.Fail($"No pixel of {colour} in any level image.");
        return default;
    }

    /// <summary>Ball centre 2 px left of the pixel's centre, so rim point 0 (radius, 0) lands on it.</summary>
    internal static Vector2 CentreLeftOf(int x, int y) => new(x - GolfBall.BallRadius + 0.5f, y + 0.5f);

    [Fact]
    public void LevelImagesAre1600By480()
    {
        for (int i = 0; i < 4; i++)
        {
            var level = LoadLevel(i);
            Assert.Equal(1600, level.Width);
            Assert.Equal(480, level.Height);
            Assert.Equal(1600, level.Mask.Width);
            Assert.Equal(480, level.Mask.Height);
            Assert.Equal(new Vector2(44, 431), level.Start);
        }
    }

    [Fact]
    public void MaskColoursAreTheOriginalBytes()
    {
        // GlobalVariables.cs:22-28; XNA's new Color(r,g,b) has alpha 255.
        Assert.Equal(new Colour(0, 0, 0, 255), GolfColours.Black);
        Assert.Equal(new Colour(0, 0, 255, 255), GolfColours.WaterBlue);
        Assert.Equal(new Colour(255, 255, 0, 255), GolfColours.SandYellow);
        Assert.Equal(new Colour(0, 255, 0, 255), GolfColours.HoleGreen);
        Assert.Equal(new Colour(14, 71, 31, 255), GolfColours.GreenGreen);
        Assert.Equal(new Colour(0, 0, 64, 255), GolfColours.ClearSpace);
        Assert.Equal(new Colour(255, 255, 255, 255), GolfColours.WhiteObject);
        Assert.NotEqual(Colour.Green, GolfColours.HoleGreen);
    }

    [Fact]
    public void CollisionIsNotAirAndNotWhite()
    {
        Assert.False(GolfColours.Collides(GolfColours.ClearSpace));
        Assert.False(GolfColours.Collides(GolfColours.WhiteObject));
        Assert.True(GolfColours.Collides(GolfColours.Black));
        Assert.True(GolfColours.Collides(GolfColours.WaterBlue));
        Assert.True(GolfColours.Collides(GolfColours.SandYellow));
        Assert.True(GolfColours.Collides(GolfColours.HoleGreen));
        Assert.True(GolfColours.Collides(GolfColours.GreenGreen));
    }

    [Fact]
    public void PortedConstantsMatchTheOriginal()
    {
        Assert.Equal(40.0f, GolfBall.DistanceScaler);
        Assert.Equal(9.81f, GolfBall.Gravity);
        Assert.Equal(1.0f, GolfBall.MaxWind);
        Assert.Equal(0.4f, GolfBall.CoefficientOfTangentialFriction);
        Assert.Equal(0.6f, GolfBall.VerticalDamping);
        Assert.Equal(1.0f, GolfBall.MinimumDistanceTravel);
        Assert.Equal(360, GolfBall.NumEdgePieces);
        Assert.Equal(50.0f, GolfBall.MaxSpeed);
        Assert.Equal(1000.0f, GolfBall.TimeAtRestBeforeNewSwing);
        Assert.Equal(2.0f, GolfBall.BallRadius);
        Assert.Equal(6.0f, GolfBall.BallSize);
        Assert.Equal(new Vector2(2, 0), GolfBall.EdgePoint(0));
    }

    [Fact]
    public void A1_BallAtTheTeeComesToRestWithinTenSeconds()
    {
        var level = LoadLevel(0);
        var ball = new GolfBall(level.Start.X, level.Start.Y, level.Width, level.Height);
        int steps = 0;
        while (!ball.HasComeToRest && steps < 600)
        {
            ball.Update(Dt, level, Vector2.Zero);
            steps++;
        }
        Assert.True(ball.HasComeToRest, $"not at rest after {steps} steps, at {ball.Position}");
        Assert.InRange(ball.Position.X, 0, level.Width - 1);
        Assert.InRange(ball.Position.Y, 0, level.Height - 1);
    }

    [Fact]
    public void A2_SameLaunchFromTheTeeLandsOnTheSamePixel()
    {
        var level = LoadLevel(0);
        var launch = new Vector2(15, -15);

        GolfBall Run()
        {
            var ball = new GolfBall(level.Start.X, level.Start.Y, level.Width, level.Height) { Velocity = launch };
            for (int i = 0; i < 300; i++) ball.Update(Dt, level, Vector2.Zero);
            return ball;
        }

        var a = Run();
        var b = Run();
        Assert.Equal((int)a.Position.X, (int)b.Position.X);
        Assert.Equal((int)a.Position.Y, (int)b.Position.Y);
        Assert.True(Vector2.Distance(a.Position, level.Start) > 10f, $"ball only reached {a.Position}");
    }

    [Fact]
    public void A3_BallOverABluePixelHitsTheWaterHazard()
    {
        var (l, x, y) = FindPixel(GolfColours.WaterBlue);
        var level = LoadLevel(l);
        var p = CentreLeftOf(x, y);
        var ball = new GolfBall(p.X, p.Y, level.Width, level.Height);
        Assert.False(ball.HitWaterHazard);
        ball.Update(Dt, level, Vector2.Zero);
        Assert.True(ball.HitWaterHazard);
    }

    [Fact]
    public void A3_BallOverAHolePixelReachesTheEndOfTheLevel()
    {
        var (l, x, y) = FindPixel(GolfColours.HoleGreen);
        var level = LoadLevel(l);
        var p = CentreLeftOf(x, y);
        var ball = new GolfBall(p.X, p.Y, level.Width, level.Height);
        Assert.False(ball.ReachedEndOfLevel);
        ball.Update(Dt, level, Vector2.Zero);
        Assert.True(ball.ReachedEndOfLevel);
    }

    [Fact]
    public void NonFiniteVelocityIsTreatedAsZero()
    {
        var level = LoadLevel(0);
        var ball = new GolfBall(level.Start.X, level.Start.Y, level.Width, level.Height)
        {
            Velocity = new Vector2(float.NaN, float.NaN),
        };
        ball.Update(Dt, level, Vector2.Zero);
        Assert.True(float.IsFinite(ball.Position.X) && float.IsFinite(ball.Position.Y));
        Assert.True(float.IsFinite(ball.Velocity.X) && float.IsFinite(ball.Velocity.Y));
    }
}
