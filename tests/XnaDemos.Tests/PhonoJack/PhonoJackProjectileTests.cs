using XnaDemos.Demos.PhonoJack;

namespace XnaDemos.Tests.PhonoJack;

/// <summary>
/// The fireball against synthetic collision maps, camera at (0, 0). Expected values come from
/// ProjectileLoader.cs:66 and Projectile.cs, typed in again here.
/// </summary>
public class PhonoJackProjectileTests
{
    private const float Dt = 1f / 60f;
    /// <summary>The update's float ms (Projectile.cs:148-150): 16.67.</summary>
    private static readonly float Ft = Math.Min(Dt * 1000f, 50f);
    private const float Speed = 0.08f; // ProjectileLoader.cs:66

    private const int WorldW = 4000, WorldH = 2000;
    private const uint Clear = 0x00FFFFFF, Solid = 0xFF000000, Sticky = 0xFF00FF00, OffGrid = 1;

    private static bool Outside(float x, float y) => x < 0 || y < 0 || x >= WorldW || y >= WorldH;

    /// <summary>Clear inside the world, 1 (NULL) outside: neither stops a fireball.</summary>
    private static uint Open(float x, float y) => Outside(x, y) ? OffGrid : Clear;

    private const float WallX = 1100f;
    private static uint Wall(float x, float y) => Outside(x, y) ? OffGrid : x >= WallX ? Solid : Clear;
    private static uint StickyWall(float x, float y) => Outside(x, y) ? OffGrid : x >= WallX ? Sticky : Clear;

    [Fact]
    public void ConstantsAreProjectileLoaderLine66()
    {
        Assert.Equal(0.08f, PhonoJackProjectile.XSpeed);
        Assert.Equal(0.0f, PhonoJackProjectile.YSpeed);
        Assert.Equal(11, PhonoJackProjectile.NumberOfFrames);
        Assert.Equal(125, PhonoJackProjectile.MsBetweenFrames);
        Assert.Equal(55, PhonoJackProjectile.FrameWidth);
        Assert.Equal(25, PhonoJackProjectile.FrameHeight);
        Assert.Equal(4, PhonoJackProjectile.RepeatSequenceStartFrame);
        Assert.Equal(3, PhonoJackProjectile.LengthOfRepeatSequence);
        Assert.Equal(4, PhonoJackProjectile.NumberOfDyingFrames);
        Assert.Equal(3, PhonoJackProjectile.NumberOfFinalFrames); // Projectile.cs:94 quirk
        Assert.Equal(0, PhonoJackProjectile.HitLeft);
        Assert.Equal(22, PhonoJackProjectile.HitRight);
        Assert.Equal(-6, PhonoJackProjectile.HitTop);
        Assert.Equal(3, PhonoJackProjectile.HitBottom);
        Assert.Equal(25, PhonoJackProjectile.StartXOffset);
        Assert.Equal(20, PhonoJackProjectile.StartYOffset);
        Assert.Equal(500, PhonoJackProjectile.UpdateBuffer); // Projectile.cs:33
        Assert.Equal(100, PhonoJackProjectile.DrawBuffer);   // Projectile.cs:34
        Assert.Equal(27, PhonoJackProjectile.OriginX);       // Projectile.cs:101
        Assert.Equal(12, PhonoJackProjectile.OriginY);
    }

    [Theory]
    [InlineData(1, 1025f)]
    [InlineData(-1, 975f)]
    public void SpawnsAtPlusOrMinus25AndPlus20(int direction, float x)
    {
        var p = new PhonoJackProjectile(Open, 1000f, 500f, direction);
        Assert.Equal(x, p.WorldX);
        Assert.Equal(520f, p.WorldY);
        Assert.Equal(direction * Speed, p.CurrentXSpeed);
        Assert.True(p.Alive && p.Active);
        Assert.Equal(0, p.Frame);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void FirstUpdateDoesNotMoveThenEachUpdateMoves008TimesTheFrameMs(int direction)
    {
        var p = new PhonoJackProjectile(Open, 600f, 300f, direction);
        float x0 = p.WorldX;
        p.Update(Dt, 0, 0);
        Assert.Equal(x0, p.WorldX); // update starts false (Projectile.cs:36)
        Assert.True(p.OnScreen);

        float step = Speed * Ft; // 1.333 px
        for (int i = 0; i < 30; i++)
        {
            float before = p.WorldX;
            p.Update(Dt, 0, 0);
            // 1e-3 px: float spacing near x 600 is about 6e-5, so the per-update difference is exact to well inside this.
            float moved = p.WorldX - before;
            Assert.True(Math.Abs(moved - direction * step) < 1e-3f, $"moved {moved}, expected {direction * step}");
            Assert.Equal(300f + 20f, p.WorldY);
        }
        Assert.Equal(direction < 0, p.FacingLeft); // drawn mirrored when heading left (Projectile.cs:122)
        Assert.True(p.Alive && p.Active);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HittingAWallStopsItAtFrame8AndRemovesIt23UpdatesLater(bool sticky)
    {
        Func<float, float, uint> map = sticky ? StickyWall : Wall;
        var p = new PhonoJackProjectile(map, 975f, 500f, 1); // starts at x 1000
        int updates = 0;
        float lastX = p.WorldX;
        while (p.Active)
        {
            lastX = p.WorldX;
            p.Update(Dt, 0, 0);
            Assert.True(++updates < 1000, "never hit the wall");
        }

        // The update the right probe (x + 22) first reached the wall.
        Assert.True(p.WorldX + 22f >= WallX, $"x {p.WorldX}");
        Assert.True(lastX + 22f < WallX, $"previous x {lastX}");
        Assert.Equal(0f, p.CurrentXSpeed);
        Assert.Equal(0f, p.CurrentYSpeed);
        Assert.Equal(8, p.Frame); // 11 - 3 (Projectile.cs:94, :214)
        Assert.Equal(0f, p.Rotation);
        Assert.True(p.Alive);

        // Each burst frame waits for more than 125 ms: 8 updates of 16.67 ms; 8 -> 9 -> 10 -> 11 (gone).
        float hitX = p.WorldX;
        for (int i = 1; i <= 22; i++)
        {
            p.Update(Dt, 0, 0);
            Assert.True(p.Alive, $"gone {i} updates after the hit");
            Assert.Equal(hitX, p.WorldX);
        }
        Assert.Equal(10, p.Frame);
        p.Update(Dt, 0, 0);
        Assert.False(p.Alive);
        Assert.Equal(10, p.Frame); // stepped back one so it can still be drawn (Projectile.cs:290)
    }

    [Fact]
    public void ACeilingHitTurnsItUpAndAFloorHitTurnsItDown()
    {
        // Solid above y 494: the top probe (y - 6) hits a fireball at y 499.
        var up = new PhonoJackProjectile((x, y) => Outside(x, y) ? OffGrid : y < 494f ? Solid : Clear, 600f, 479f, 1);
        up.Update(Dt, 0, 0);
        up.Update(Dt, 0, 0);
        Assert.False(up.Active);
        Assert.Equal(-(float)(Math.PI / 2.0), up.Rotation);

        // Solid from y 502: only the bottom probe (y + 3) hits a fireball at y 499.
        var down = new PhonoJackProjectile((x, y) => Outside(x, y) ? OffGrid : y >= 502f ? Solid : Clear, 600f, 479f, 1);
        down.Update(Dt, 0, 0);
        down.Update(Dt, 0, 0);
        Assert.False(down.Active);
        Assert.Equal(+(float)(Math.PI / 2.0), down.Rotation);
    }

    [Fact]
    public void InTheOpenItLivesUntilMoreThan500PxPastTheView()
    {
        // The map ends at x 1500 (NULL beyond), well before the 1780 removal line.
        var p = new PhonoJackProjectile((x, y) => x >= 1500f ? OffGrid : Clear, 1200f, 300f, 1);
        float lastScreenX = p.WorldX;
        int updates = 0;
        while (p.Alive)
        {
            Assert.True(p.WorldX <= 1280f + 500f, $"alive at screen x {p.WorldX}");
            lastScreenX = p.ScreenX;
            p.Update(Dt, 0, 0);
            Assert.True(++updates < 2000, "never removed");
            if (p.Alive) Assert.True(p.ScreenX <= 1780f, $"alive at screen x {p.ScreenX}");
        }
        Assert.True(p.ScreenX > 1780f, $"removed at screen x {p.ScreenX}");
        Assert.True(lastScreenX <= 1780f);
        Assert.True(p.Active); // removed by distance, not by a hit; off the world grid (NULL) is not a hit

        // Drawn only within 100 px of the view.
        var q = new PhonoJackProjectile(Open, 1300f, 300f, 1); // x 1325: off screen by 45, inside 100
        q.Update(Dt, 0, 0);
        Assert.True(q.OnScreen);
        var r = new PhonoJackProjectile(Open, 1400f, 300f, 1); // x 1425: beyond 1380
        r.Update(Dt, 0, 0);
        Assert.False(r.OnScreen);
        Assert.True(r.Alive);
    }

    [Fact]
    public void FlightAnimationRunsFrames0To6ThenLoops4To6()
    {
        var p = new PhonoJackProjectile(Open, 100f, 300f, 1);
        var frames = new List<int> { p.Frame };
        for (int i = 0; i < 8 * 14; i++)
        {
            p.Update(Dt, 0, 0);
            if (p.Frame != frames[^1]) frames.Add(p.Frame);
        }
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 4, 5, 6, 4, 5, 6 }, frames.Take(13).ToArray());
        Assert.True(p.Active && p.Alive);
    }
}
