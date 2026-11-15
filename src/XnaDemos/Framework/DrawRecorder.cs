using System.Drawing;
using System.Numerics;

namespace XnaDemos.Framework;

/// <summary>
/// Records every <see cref="IDraw2D"/> call as a <see cref="DrawCommand"/> in call order, with
/// vertices already in final virtual pixels. Tests assert on <see cref="Commands"/>; the host
/// submits them each frame after <see cref="Clear"/>.
/// </summary>
public sealed class DrawRecorder : IDraw2D
{
    /// <summary>Provisional per-char width estimate for <see cref="MeasureText"/>, as a fraction of size.</summary>
    public const float CharWidthFactor = 0.5f;

    private static readonly int[] QuadIndices = { 0, 1, 2, 0, 2, 3 };

    private readonly List<DrawCommand> _commands = new();
    private Matrix3x2 _transform = Matrix3x2.Identity;
    private SortMode _sortMode = SortMode.Deferred;
    private bool _inBegin;
    private int _beginIndex;

    public IReadOnlyList<DrawCommand> Commands => _commands;

    /// <summary>Forgets the recorded commands (start of each frame).</summary>
    public void Clear()
    {
        _commands.Clear();
        _transform = Matrix3x2.Identity;
        _sortMode = SortMode.Deferred;
        _inBegin = false;
    }

    public void Begin(Matrix3x2 transform, SortMode sortMode = SortMode.Deferred)
    {
        if (_inBegin) throw new InvalidOperationException("Begin called twice without End.");
        _inBegin = true;
        _transform = transform;
        _sortMode = sortMode;
        _beginIndex = _commands.Count;
    }

    public void End()
    {
        if (!_inBegin) throw new InvalidOperationException("End called without Begin.");
        if (_sortMode == SortMode.BackToFront)
        {
            // Stable: equal depths keep call order. Larger depth (further back) first.
            var block = _commands.GetRange(_beginIndex, _commands.Count - _beginIndex)
                .Select((c, i) => (c, i))
                .OrderByDescending(x => x.c.LayerDepth)
                .ThenBy(x => x.i)
                .Select(x => x.c)
                .ToList();
            for (int i = 0; i < block.Count; i++) _commands[_beginIndex + i] = block[i];
        }
        _inBegin = false;
        _transform = Matrix3x2.Identity;
        _sortMode = SortMode.Deferred;
    }

    public void Sprite(ITexture texture, Vector2 position, RectangleF? source, Colour tint, float rotation,
                       Vector2 origin, Vector2 scale, SpriteFlip flip, float layerDepth)
    {
        var src = source ?? new RectangleF(0, 0, texture.Width, texture.Height);
        var size = new Vector2(src.Width * scale.X, src.Height * scale.Y);
        var corners = SpriteCorners(position, size, origin * scale, rotation);
        AddSprite(texture, corners, src, tint, flip, layerDepth);
    }

    public void Sprite(ITexture texture, Vector2 position, RectangleF? source, Colour tint, float rotation,
                       Vector2 origin, float scale, SpriteFlip flip, float layerDepth) =>
        Sprite(texture, position, source, tint, rotation, origin, new Vector2(scale), flip, layerDepth);

    public void Sprite(ITexture texture, Vector2 position, Colour tint) =>
        Sprite(texture, position, null, tint, 0f, Vector2.Zero, Vector2.One, SpriteFlip.None, 0f);

    public void Sprite(ITexture texture, RectangleF destination, RectangleF? source, Colour tint)
    {
        var src = source ?? new RectangleF(0, 0, texture.Width, texture.Height);
        var corners = SpriteCorners(new Vector2(destination.X, destination.Y),
            new Vector2(destination.Width, destination.Height), Vector2.Zero, 0f);
        AddSprite(texture, corners, src, tint, SpriteFlip.None, 0f);
    }

    public void Rect(RectangleF rect, Colour colour)
    {
        var v = new[]
        {
            new Vertex(T(rect.Left, rect.Top), Vector2.Zero, colour),
            new Vertex(T(rect.Right, rect.Top), Vector2.Zero, colour),
            new Vertex(T(rect.Right, rect.Bottom), Vector2.Zero, colour),
            new Vertex(T(rect.Left, rect.Bottom), Vector2.Zero, colour),
        };
        _commands.Add(new TrianglesCommand(null, v, (int[])QuadIndices.Clone(), 0f));
    }

    public void RectOutline(RectangleF rect, Colour colour, float thickness = 1f)
    {
        float t = thickness;
        var sides = new[]
        {
            new RectangleF(rect.Left, rect.Top, rect.Width, t),                 // top
            new RectangleF(rect.Left, rect.Bottom - t, rect.Width, t),          // bottom
            new RectangleF(rect.Left, rect.Top + t, t, rect.Height - 2 * t),    // left
            new RectangleF(rect.Right - t, rect.Top + t, t, rect.Height - 2 * t), // right
        };
        var verts = new List<Vertex>(16);
        var idx = new List<int>(24);
        foreach (var s in sides)
        {
            int b = verts.Count;
            verts.Add(new Vertex(T(s.Left, s.Top), Vector2.Zero, colour));
            verts.Add(new Vertex(T(s.Right, s.Top), Vector2.Zero, colour));
            verts.Add(new Vertex(T(s.Right, s.Bottom), Vector2.Zero, colour));
            verts.Add(new Vertex(T(s.Left, s.Bottom), Vector2.Zero, colour));
            foreach (int q in QuadIndices) idx.Add(b + q);
        }
        _commands.Add(new TrianglesCommand(null, verts.ToArray(), idx.ToArray(), 0f));
    }

    public void Line(Vector2 a, Vector2 b, float width, Colour colour)
    {
        var d = b - a;
        float len = d.Length();
        var n = len > 0f ? new Vector2(-d.Y, d.X) / len * (width * 0.5f) : Vector2.Zero;
        var v = new[]
        {
            new Vertex(T(a + n), Vector2.Zero, colour),
            new Vertex(T(b + n), Vector2.Zero, colour),
            new Vertex(T(b - n), Vector2.Zero, colour),
            new Vertex(T(a - n), Vector2.Zero, colour),
        };
        _commands.Add(new TrianglesCommand(null, v, (int[])QuadIndices.Clone(), 0f));
    }

    public void Circle(Vector2 centre, float radius, Colour colour, int segments = 32)
    {
        if (segments < 3) segments = 3;
        var v = new Vertex[segments + 1];
        v[0] = new Vertex(T(centre), Vector2.Zero, colour);
        for (int i = 0; i < segments; i++)
        {
            float a = i * MathF.Tau / segments;
            v[i + 1] = new Vertex(T(centre + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius), Vector2.Zero, colour);
        }
        var idx = new int[segments * 3];
        for (int i = 0; i < segments; i++)
        {
            idx[i * 3] = 0;
            idx[i * 3 + 1] = i + 1;
            idx[i * 3 + 2] = (i + 1) % segments + 1;
        }
        _commands.Add(new TrianglesCommand(null, v, idx, 0f));
    }

    public void Polygon(Vector2[] points, Colour colour)
    {
        if (points.Length < 3) return;
        var v = new Vertex[points.Length];
        for (int i = 0; i < points.Length; i++) v[i] = new Vertex(T(points[i]), Vector2.Zero, colour);
        var idx = new int[(points.Length - 2) * 3];
        for (int i = 1; i < points.Length - 1; i++)
        {
            idx[(i - 1) * 3] = 0;
            idx[(i - 1) * 3 + 1] = i;
            idx[(i - 1) * 3 + 2] = i + 1;
        }
        _commands.Add(new TrianglesCommand(null, v, idx, 0f));
    }

    public void Triangles(ITexture? texture, Vertex[] vertices, int[] indices)
    {
        var v = new Vertex[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
            v[i] = vertices[i] with { Position = T(vertices[i].Position) };
        _commands.Add(new TrianglesCommand(texture, v, (int[])indices.Clone(), 0f));
    }

    public void Text(string text, Vector2 position, Colour colour, float size, TextAlign align = TextAlign.Left)
    {
        // Text is not rotated; a zooming transform scales its size by sqrt(|det|).
        float zoom = MathF.Sqrt(MathF.Abs(_transform.GetDeterminant()));
        _commands.Add(new TextCommand(TextSanitizer.ToAscii(text), T(position), colour, size * zoom, align, 0f));
    }

    public Vector2 MeasureText(string text, float size) =>
        new(TextSanitizer.ToAscii(text).Length * size * CharWidthFactor, size);

    /// <summary>
    /// Untransformed sprite corners TL, TR, BR, BL (BH SpriteMath.Corners): local corner minus the
    /// scaled origin, rotated clockwise on screen (y down), plus position.
    /// </summary>
    public static Vector2[] SpriteCorners(Vector2 position, Vector2 size, Vector2 scaledOrigin, float rotation)
    {
        float cos = MathF.Cos(rotation);
        float sin = MathF.Sin(rotation);

        Vector2 Place(float x, float y)
        {
            float lx = x - scaledOrigin.X;
            float ly = y - scaledOrigin.Y;
            return new Vector2(lx * cos - ly * sin, lx * sin + ly * cos) + position;
        }

        return new[] { Place(0, 0), Place(size.X, 0), Place(size.X, size.Y), Place(0, size.Y) };
    }

    private void AddSprite(ITexture texture, Vector2[] corners, RectangleF src, Colour tint, SpriteFlip flip, float layerDepth)
    {
        float tw = texture.Width > 0 ? texture.Width : 1;
        float th = texture.Height > 0 ? texture.Height : 1;
        float u0 = src.Left / tw, v0 = src.Top / th, u1 = src.Right / tw, v1 = src.Bottom / th;
        if ((flip & SpriteFlip.FlipHorizontally) != 0) (u0, u1) = (u1, u0);
        if ((flip & SpriteFlip.FlipVertically) != 0) (v0, v1) = (v1, v0);

        var v = new[]
        {
            new Vertex(T(corners[0]), new Vector2(u0, v0), tint),
            new Vertex(T(corners[1]), new Vector2(u1, v0), tint),
            new Vertex(T(corners[2]), new Vector2(u1, v1), tint),
            new Vertex(T(corners[3]), new Vector2(u0, v1), tint),
        };
        _commands.Add(new TrianglesCommand(texture, v, (int[])QuadIndices.Clone(), layerDepth));
    }

    private Vector2 T(Vector2 p) => Vector2.Transform(p, _transform);
    private Vector2 T(float x, float y) => Vector2.Transform(new Vector2(x, y), _transform);
}
