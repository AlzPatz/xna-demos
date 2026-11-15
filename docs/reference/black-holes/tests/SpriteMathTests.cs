using System.Drawing;
using System.Numerics;
using GameTest;

namespace BlackHolesAndAssSteriods.Tests;

public class SpriteMathTests
{
    // 1e-3: the expected values are rounded thirds (419.333 = 419 1/3), so exact match isn't possible.
    private const float Tol = 1e-3f;

    private static readonly Vector2 ShipSize = new(614, 629);
    private static readonly Vector2 ShipOrigin = new(307f, 419.333f);
    private static readonly RectangleF ShipDest = new(100, 100, 50, 50);

    private static void Near(float ex, float ey, Vector2 actual)
    {
        Assert.InRange(actual.X, ex - Tol, ex + Tol);
        Assert.InRange(actual.Y, ey - Tol, ey + Tol);
    }

    [Fact]
    public void ShipUnrotatedCorners()
    {
        var c = SpriteMath.Corners(ShipDest, ShipSize, ShipOrigin, 0f);
        Near(75f, 66.667f, c[0]);
        Near(125f, 66.667f, c[1]);
        Near(125f, 116.667f, c[2]);
        Near(75f, 116.667f, c[3]);
    }

    [Fact]
    public void ShipRotatedQuarterTurnClockwiseAboutOrigin()
    {
        var c = SpriteMath.Corners(ShipDest, ShipSize, ShipOrigin, MathF.PI / 2f);
        // (x, y) about (100,100) -> (-y, x) on a y-down screen is clockwise.
        Near(133.333f, 75f, c[0]);
        Near(133.333f, 125f, c[1]);
        Near(83.333f, 125f, c[2]);
        Near(83.333f, 75f, c[3]);
    }

    [Fact]
    public void ZeroOriginFullDestCoversSurface()
    {
        var c = SpriteMath.Corners(new RectangleF(0, 0, 1024, 768), ShipSize, Vector2.Zero, 0f);
        Near(0f, 0f, c[0]);
        Near(1024f, 0f, c[1]);
        Near(1024f, 768f, c[2]);
        Near(0f, 768f, c[3]);
        Near(512f, 384f, SpriteMath.Centre(new RectangleF(0, 0, 1024, 768), ShipSize, Vector2.Zero, 0f));
    }

    [Fact]
    public void CentreIsMidpointOfTopLeftAndBottomRight()
    {
        Near(100f, 91.667f, SpriteMath.Centre(ShipDest, ShipSize, ShipOrigin, 0f));
        Near(108.333f, 100f, SpriteMath.Centre(ShipDest, ShipSize, ShipOrigin, MathF.PI / 2f));
    }

    [Theory]
    [InlineData(0f, 0f, -512f, 384f)]
    [InlineData(1024f, 0f, 512f, 384f)]
    [InlineData(0f, 768f, -512f, -384f)]
    [InlineData(1024f, 768f, 512f, -384f)]
    [InlineData(512f, 384f, 0f, 0f)]
    public void XnaToYakMapsCornersAndCentre(float x, float y, float ex, float ey) =>
        Near(ex, ey, SpriteMath.XnaToYak(new Vector2(x, y)));
}
