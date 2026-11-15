using System.Drawing;
using System.Numerics;

namespace XnaDemos.Framework;

/// <summary>XNA SpriteEffects.</summary>
[Flags]
public enum SpriteFlip
{
    None = 0,
    FlipHorizontally = 1,
    FlipVertically = 2,
}

/// <summary>XNA SpriteSortMode, the two modes the ports use.</summary>
public enum SortMode
{
    /// <summary>Draw order = call order.</summary>
    Deferred,
    /// <summary>Within one Begin/End, larger layerDepth draws first (stable for equal depths).</summary>
    BackToFront,
}

public enum TextAlign
{
    Left,
    Centre,
    Right,
}

/// <summary>A vertex in virtual pixels with a texture coordinate (0..1) and a colour.</summary>
public readonly record struct Vertex(Vector2 Position, Vector2 Uv, Colour Colour);

/// <summary>
/// XNA-style 2D drawing in the demo's virtual pixels: (0,0) top-left, y down. Calls are drawn in
/// call order (SpriteBatch Deferred) unless a Begin asks for <see cref="SortMode.BackToFront"/>.
/// Calls outside Begin/End use the identity transform.
/// </summary>
public interface IDraw2D
{
    /// <summary>Like SpriteBatch.Begin(transformMatrix): the transform applies to every vertex.</summary>
    void Begin(Matrix3x2 transform, SortMode sortMode = SortMode.Deferred);
    void End();

    /// <summary>
    /// SpriteBatch.Draw(texture, position, source, color, rotation, origin, scale, effects, layerDepth):
    /// size = source size * scale; origin in source pixels lands on position; rotation clockwise
    /// radians about the origin; flip mirrors the texture inside the same corners.
    /// </summary>
    void Sprite(ITexture texture, Vector2 position, RectangleF? source, Colour tint, float rotation,
                Vector2 origin, Vector2 scale, SpriteFlip flip, float layerDepth);

    /// <summary>Same with a uniform scale.</summary>
    void Sprite(ITexture texture, Vector2 position, RectangleF? source, Colour tint, float rotation,
                Vector2 origin, float scale, SpriteFlip flip, float layerDepth);

    /// <summary>SpriteBatch.Draw(texture, position, color).</summary>
    void Sprite(ITexture texture, Vector2 position, Colour tint);

    /// <summary>SpriteBatch.Draw(texture, destinationRectangle, source, color).</summary>
    void Sprite(ITexture texture, RectangleF destination, RectangleF? source, Colour tint);

    void Rect(RectangleF rect, Colour colour);
    void RectOutline(RectangleF rect, Colour colour, float thickness = 1f);

    /// <summary>A quad of the given width centred on the segment a-b.</summary>
    void Line(Vector2 a, Vector2 b, float width, Colour colour);

    /// <summary>A filled circle as a fan of <paramref name="segments"/> triangles.</summary>
    void Circle(Vector2 centre, float radius, Colour colour, int segments = 32);

    /// <summary>A filled convex polygon (fan from the first point).</summary>
    void Polygon(Vector2[] points, Colour colour);

    /// <summary>Arbitrary triangles; texture null = untextured.</summary>
    void Triangles(ITexture? texture, Vertex[] vertices, int[] indices);

    /// <summary>
    /// Text at <paramref name="position"/> (the top-left for Left, top-centre for Centre, top-right for
    /// Right); size is the line height in pixels. Characters outside printable ASCII become '?'.
    /// </summary>
    void Text(string text, Vector2 position, Colour colour, float size, TextAlign align = TextAlign.Left);

    /// <summary>Estimated text size: <see cref="DrawRecorder.CharWidthFactor"/> * size per char, by size.</summary>
    Vector2 MeasureText(string text, float size);
}

/// <summary>A recorded draw call, in submission order.</summary>
public abstract record DrawCommand(float LayerDepth);

/// <summary>Triangles with vertices already multiplied by the Begin transform.</summary>
public sealed record TrianglesCommand(ITexture? Texture, Vertex[] Vertices, int[] Indices, float LayerDepth)
    : DrawCommand(LayerDepth);

/// <summary>Text, already ASCII-sanitised, with its position transformed.</summary>
public sealed record TextCommand(string Text, Vector2 Position, Colour Colour, float Size, TextAlign Align, float LayerDepth)
    : DrawCommand(LayerDepth);

public static class TextSanitizer
{
    /// <summary>Replaces every char outside printable ASCII (0x20-0x7E) with '?' (rule G3).</summary>
    public static string ToAscii(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        bool clean = true;
        foreach (char c in text)
        {
            if (c < 0x20 || c > 0x7E) { clean = false; break; }
        }
        if (clean) return text;

        var chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (chars[i] < 0x20 || chars[i] > 0x7E) chars[i] = '?';
        }
        return new string(chars);
    }
}
