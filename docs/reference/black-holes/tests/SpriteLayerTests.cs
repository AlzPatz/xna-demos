using System.Numerics;
using GameTest;
using Yak2D;
using RectangleF = System.Drawing.RectangleF;

namespace BlackHolesAndAssSteriods.Tests;

public class SpriteLayerTests
{
    // Same spread as SpriteMathTests: expected values are rounded thirds.
    private const float Tol = 1e-3f;

    private static SpriteLayer NewLayer() =>
        new(new Dictionary<string, Vector2> { ["Ship"] = new(614, 629) });

    private static void DrawTwelve(SpriteLayer layer)
    {
        for (int i = 0; i < 12; i++)
            layer.Draw("Ship", new RectangleF(10 * i, 20, 50, 50), Colour.White, 0.1f * i, new Vector2(307f, 419.333f));
    }

    [Fact]
    public void TwelveDrawsGetStrictlyDecreasingDepthOnOneLayer()
    {
        var layer = NewLayer();
        layer.BeginFrame();
        DrawTwelve(layer);

        var q = layer.Quads;
        Assert.Equal(12, q.Count);
        for (int i = 1; i < q.Count; i++)
            Assert.True(q[i].Depth < q[i - 1].Depth, $"depth {i} ({q[i].Depth}) not below {i - 1} ({q[i - 1].Depth})");
        Assert.Single(q.Select(x => x.Layer).Distinct());
        Assert.InRange(q[0].Layer, 0, 9);
        Assert.All(q, x => Assert.InRange(x.Depth, 0f, 1f));
    }

    [Fact]
    public void BeginFrameRestartsDepthSequence()
    {
        var layer = NewLayer();
        layer.BeginFrame();
        DrawTwelve(layer);
        var first = layer.Quads.Select(x => x.Depth).ToArray();

        layer.BeginFrame();
        Assert.Empty(layer.Quads);
        DrawTwelve(layer);
        Assert.Equal(first, layer.Quads.Select(x => x.Depth).ToArray());
    }

    [Fact]
    public void DrawStretchedFullSurfaceIsCentredAndFullSize()
    {
        var layer = NewLayer();
        layer.BeginFrame();
        layer.DrawStretched("Ship", 0, 0, 1024, 768);

        var q = Assert.Single(layer.Quads);
        Assert.InRange(q.CentreYak.X, -Tol, Tol);
        Assert.InRange(q.CentreYak.Y, -Tol, Tol);
        Assert.Equal(1024f, q.Width);
        Assert.Equal(768f, q.Height);
        Assert.Equal(0f, q.Rotation);
    }

    [Fact]
    public void ShipQuadCentreIsConvertedToYakSpace()
    {
        var layer = NewLayer();
        layer.BeginFrame();
        layer.Draw("Ship", new RectangleF(100, 100, 50, 50), Colour.White, 0f, new Vector2(307f, 419.333f));

        // XNA centre (100, 91.667) -> (100-512, 384-91.667).
        var q = Assert.Single(layer.Quads);
        Assert.InRange(q.CentreYak.X, -412f - Tol, -412f + Tol);
        Assert.InRange(q.CentreYak.Y, 292.333f - Tol, 292.333f + Tol);
    }

    [Fact]
    public void UnknownTextureThrowsNamingIt()
    {
        var layer = NewLayer();
        var ex = Assert.Throws<KeyNotFoundException>(() => layer.DrawStretched("Nope", 0, 0, 1, 1));
        Assert.Contains("Nope", ex.Message);
    }

    [Fact]
    public void SpriteTestSceneDrawsShipCases()
    {
        var layer = NewLayer();
        layer.BeginFrame();
        SpriteTestScene.Draw(layer);
        Assert.Equal(3, layer.Quads.Count);
        Assert.All(layer.Quads, x => Assert.Equal("Ship", x.Texture));
    }
}
