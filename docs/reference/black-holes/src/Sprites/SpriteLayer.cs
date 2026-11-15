using System.Numerics;
using RectangleF = System.Drawing.RectangleF;
using Yak2D;

namespace GameTest;

/// <summary>One recorded sprite, ready for Yak2D: centre in Yak2D screen space, size, clockwise rotation.</summary>
public readonly record struct SpriteQuad(
    string Texture, Vector2 CentreYak, float Width, float Height, float Rotation, Colour Tint, int Layer, float Depth);

/// <summary>
/// XNA <c>SpriteBatch.Draw</c> semantics with <c>SpriteSortMode.Deferred</c>: draw order is call order.
/// Records quads only; uses Yak2D's <see cref="Colour"/> value type but makes no service or GPU calls.
/// YakHost submits <see cref="Quads"/> each frame.
/// </summary>
public sealed class SpriteLayer
{
    /// <summary>Every sprite goes on this one draw-stage layer (Yak2D drops layers above 9).</summary>
    public const int Layer = 0;

    /// <summary>
    /// Depth of the first draw in a frame. Yak2D sorts Depth descending within a layer, so each later
    /// call gets a strictly lower depth and draws on top (painter's order). Assumes Yak2D depth is 0..1.
    /// </summary>
    public const float FirstDepth = 1f - DepthStep;

    /// <summary>Depth decrement per call; well above float spacing near 1 (~6e-8), room for 99,999 draws per frame.</summary>
    public const float DepthStep = 1e-5f;

    private readonly IReadOnlyDictionary<string, Vector2> _textureSizes;
    private readonly List<SpriteQuad> _quads = new();
    private int _drawIndex;

    public SpriteLayer(IReadOnlyDictionary<string, Vector2> textureSizes)
    {
        _textureSizes = textureSizes;
    }

    public IReadOnlyList<SpriteQuad> Quads => _quads;

    /// <summary>Clears the recorded quads and restarts the depth counter.</summary>
    public void BeginFrame()
    {
        _quads.Clear();
        _drawIndex = 0;
    }

    /// <summary>Source size in pixels of a loaded texture (XNA's Texture2D.Width/Height).</summary>
    public Vector2 SizeOf(string texture)
    {
        if (!_textureSizes.TryGetValue(texture, out var size))
            throw new KeyNotFoundException($"Unknown texture '{texture}'.");
        return size;
    }

    /// <summary>
    /// Like XNA's <c>Draw(texture, dest, null, tint, rotation, origin, SpriteEffects.None, depth)</c>:
    /// dest.X/Y is where the origin (in source-texture pixels) lands; rotation is clockwise radians about it.
    /// </summary>
    public void Draw(string texture, RectangleF dest, Colour tint, float rotation, Vector2 originTexPx)
    {
        if (!_textureSizes.TryGetValue(texture, out var size))
            throw new KeyNotFoundException($"Unknown texture '{texture}'.");

        float depth = FirstDepth - _drawIndex * DepthStep;
        if (depth <= 0f)
            throw new InvalidOperationException($"Too many sprite draws in one frame ({_drawIndex + 1}); depth counter exhausted.");
        _drawIndex++;

        var centre = SpriteMath.XnaToYak(SpriteMath.Centre(dest, size, originTexPx, rotation));
        _quads.Add(new SpriteQuad(texture, centre, dest.Width, dest.Height, rotation, tint, Layer, depth));
    }

    /// <summary>Full-image draw with origin (0,0) and no rotation (e.g. the menu at legacy line 1794).</summary>
    public void DrawStretched(string texture, float x, float y, float w, float h) =>
        Draw(texture, new RectangleF(x, y, w, h), Colour.White, 0f, Vector2.Zero);
}

/// <summary>What <c>--sprite-test</c> draws: a full-surface Ship, then the Ship acceptance cases.</summary>
public static class SpriteTestScene
{
    public static readonly Vector2 ShipOrigin = new(307f, 419.333f);

    public static void Draw(SpriteLayer sprites)
    {
        sprites.DrawStretched("Ship", 0, 0, Letterbox.VirtualWidth, Letterbox.VirtualHeight);
        sprites.Draw("Ship", new RectangleF(100, 100, 50, 50), Colour.White, 0f, ShipOrigin);
        sprites.Draw("Ship", new RectangleF(200, 100, 50, 50), Colour.White, MathF.PI / 2f, ShipOrigin);
    }
}
