using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Tests;

public class DrawRecorderTests
{
    private static readonly FakeTexture Tex64x32 = new("test/tex", 64, 32);

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
    }

    private static TrianglesCommand DrawFlippedRotatedSprite(DrawRecorder rec)
    {
        rec.Sprite(Tex64x32, new Vector2(100, 50), null, Colour.White, MathF.PI / 2f,
            new Vector2(16, 8), new Vector2(2, 2), SpriteFlip.FlipHorizontally, 0.5f);
        return Assert.IsType<TrianglesCommand>(rec.Commands[rec.Commands.Count - 1]);
    }

    [Fact]
    public void SpriteWithOriginRotationScaleAndFlipHasXnaCorners()
    {
        // 64x32 texture, whole source, scale 2 -> 128x64; origin (16,8) * 2 = (32,16).
        // Local corners minus origin: TL (-32,-16), TR (96,-16), BR (96,48), BL (-32,48).
        // Rotate pi/2 clockwise on screen (y down): (x,y) -> (x cos - y sin, x sin + y cos) = (-y, x).
        //   TL -> (16,-32), TR -> (16,96), BR -> (-48,96), BL -> (-48,-32); plus position (100,50):
        //   TL (116,18), TR (116,146), BR (52,146), BL (52,18).
        // FlipHorizontally swaps U only; the corners stay put.
        var cmd = DrawFlippedRotatedSprite(new DrawRecorder());

        Assert.Same(Tex64x32, cmd.Texture);
        Assert.Equal(4, cmd.Vertices.Length);
        AssertNear(new Vector2(116, 18), cmd.Vertices[0].Position);
        AssertNear(new Vector2(116, 146), cmd.Vertices[1].Position);
        AssertNear(new Vector2(52, 146), cmd.Vertices[2].Position);
        AssertNear(new Vector2(52, 18), cmd.Vertices[3].Position);

        Assert.Equal(new Vector2(1, 0), cmd.Vertices[0].Uv);
        Assert.Equal(new Vector2(0, 0), cmd.Vertices[1].Uv);
        Assert.Equal(new Vector2(0, 1), cmd.Vertices[2].Uv);
        Assert.Equal(new Vector2(1, 1), cmd.Vertices[3].Uv);

        Assert.Equal(new[] { 0, 1, 2, 0, 2, 3 }, cmd.Indices);
        Assert.Equal(0.5f, cmd.LayerDepth);
        Assert.All(cmd.Vertices, v => Assert.Equal(Colour.White, v.Colour));
    }

    [Fact]
    public void FlipVerticallySwapsV()
    {
        var rec = new DrawRecorder();
        rec.Sprite(Tex64x32, Vector2.Zero, null, Colour.White, 0f, Vector2.Zero, Vector2.One, SpriteFlip.FlipVertically, 0f);
        var cmd = Assert.IsType<TrianglesCommand>(Assert.Single(rec.Commands));
        Assert.Equal(new Vector2(0, 1), cmd.Vertices[0].Uv);
        Assert.Equal(new Vector2(1, 0), cmd.Vertices[2].Uv);
        AssertNear(new Vector2(64, 32), cmd.Vertices[2].Position);
    }

    [Fact]
    public void BeginTransformMovesCornersAsVectorTransform()
    {
        // Row-vector order: scale 2, then rotate pi/2, then translate (10,20).
        var m = Matrix3x2.CreateScale(2f) * Matrix3x2.CreateRotation(MathF.PI / 2f) * Matrix3x2.CreateTranslation(10, 20);

        var plain = DrawFlippedRotatedSprite(new DrawRecorder());
        var rec = new DrawRecorder();
        rec.Begin(m);
        var moved = DrawFlippedRotatedSprite(rec);
        rec.End();

        for (int i = 0; i < 4; i++)
        {
            AssertNear(Vector2.Transform(plain.Vertices[i].Position, m), moved.Vertices[i].Position);
            Assert.Equal(plain.Vertices[i].Uv, moved.Vertices[i].Uv);
        }

        // By hand for TL (116,18): scale -> (232,36); rotate (x,y) -> (-y,x) -> (-36,232); + (10,20) -> (-26,252).
        AssertNear(new Vector2(-26, 252), moved.Vertices[0].Position);
    }

    [Fact]
    public void BeginTransformAppliesToRects()
    {
        var m = Matrix3x2.CreateScale(2f) * Matrix3x2.CreateRotation(MathF.PI / 2f) * Matrix3x2.CreateTranslation(10, 20);
        var rec = new DrawRecorder();
        rec.Begin(m);
        rec.Rect(new RectangleF(0, 0, 10, 5), Colour.Red);
        rec.End();

        // (0,0)->(10,20); (10,0)->(20,0)->(0,20)->(10,40); (10,5)->(20,10)->(-10,20)->(0,40); (0,5)->(0,10)->(-10,0)->(0,20).
        var cmd = Assert.IsType<TrianglesCommand>(Assert.Single(rec.Commands));
        Assert.Null(cmd.Texture);
        AssertNear(new Vector2(10, 20), cmd.Vertices[0].Position);
        AssertNear(new Vector2(10, 40), cmd.Vertices[1].Position);
        AssertNear(new Vector2(0, 40), cmd.Vertices[2].Position);
        AssertNear(new Vector2(0, 20), cmd.Vertices[3].Position);
    }

    [Fact]
    public void SourceRectGivesUvs()
    {
        var rec = new DrawRecorder();
        rec.Sprite(Tex64x32, new Vector2(5, 6), new RectangleF(16, 8, 32, 16), Colour.White, 0f, Vector2.Zero, Vector2.One, SpriteFlip.None, 0f);
        var cmd = Assert.IsType<TrianglesCommand>(Assert.Single(rec.Commands));

        Assert.Equal(new Vector2(0.25f, 0.25f), cmd.Vertices[0].Uv);
        Assert.Equal(new Vector2(0.75f, 0.25f), cmd.Vertices[1].Uv);
        Assert.Equal(new Vector2(0.75f, 0.75f), cmd.Vertices[2].Uv);
        Assert.Equal(new Vector2(0.25f, 0.75f), cmd.Vertices[3].Uv);
        // Size comes from the source rect: 32x16 at (5,6).
        AssertNear(new Vector2(5, 6), cmd.Vertices[0].Position);
        AssertNear(new Vector2(37, 22), cmd.Vertices[2].Position);
    }

    [Fact]
    public void DestinationSpriteStretchesToRect()
    {
        var rec = new DrawRecorder();
        rec.Sprite(Tex64x32, new RectangleF(10, 20, 100, 50), new RectangleF(0, 0, 32, 32), Colour.Blue);
        var cmd = Assert.IsType<TrianglesCommand>(Assert.Single(rec.Commands));
        AssertNear(new Vector2(10, 20), cmd.Vertices[0].Position);
        AssertNear(new Vector2(110, 70), cmd.Vertices[2].Position);
        Assert.Equal(new Vector2(0.5f, 1f), cmd.Vertices[2].Uv);
        Assert.Equal(Colour.Blue, cmd.Vertices[0].Colour);
    }

    [Fact]
    public void NonAsciiTextIsRecordedAsQuestionMarks()
    {
        var rec = new DrawRecorder();
        rec.Text("café", new Vector2(1, 2), Colour.White, 20f);
        var cmd = Assert.IsType<TextCommand>(Assert.Single(rec.Commands));
        Assert.Equal("caf?", cmd.Text);
        Assert.Equal(new Vector2(1, 2), cmd.Position);
        Assert.Equal(20f, cmd.Size);
        Assert.Equal(TextAlign.Left, cmd.Align);
    }

    [Theory]
    [InlineData("café", "caf?")]
    [InlineData("tab\there", "tab?here")]
    [InlineData("• bullet ©", "? bullet ?")]
    [InlineData(" !~plain ASCII~", " !~plain ASCII~")]
    [InlineData("", "")]
    public void TextSanitizerReplacesOutsidePrintableAscii(string input, string expected) =>
        Assert.Equal(expected, TextSanitizer.ToAscii(input));

    [Fact]
    public void TextPositionFollowsTransformAndZoom()
    {
        var rec = new DrawRecorder();
        rec.Begin(Matrix3x2.CreateScale(2f) * Matrix3x2.CreateTranslation(5, 5));
        rec.Text("hi", new Vector2(10, 10), Colour.White, 12f, TextAlign.Centre);
        rec.End();
        var cmd = Assert.IsType<TextCommand>(Assert.Single(rec.Commands));
        AssertNear(new Vector2(25, 25), cmd.Position);
        Assert.Equal(24f, cmd.Size, 3);
        Assert.Equal(TextAlign.Centre, cmd.Align);
    }

    [Fact]
    public void DeferredKeepsCallOrderBackToFrontSortsByDepthDescendingStable()
    {
        var a = new FakeTexture("a", 1, 1);
        var b = new FakeTexture("b", 1, 1);
        var c = new FakeTexture("c", 1, 1);
        var d = new FakeTexture("d", 1, 1);

        var rec = new DrawRecorder();
        rec.Begin(Matrix3x2.Identity);
        rec.Sprite(a, Vector2.Zero, null, Colour.White, 0f, Vector2.Zero, 1f, SpriteFlip.None, 0.2f);
        rec.Sprite(b, Vector2.Zero, null, Colour.White, 0f, Vector2.Zero, 1f, SpriteFlip.None, 0.8f);
        rec.End();
        Assert.Equal(new[] { "a", "b" }, rec.Commands.Select(x => ((TrianglesCommand)x).Texture!.Name).ToArray());

        rec.Clear();
        rec.Begin(Matrix3x2.Identity, SortMode.BackToFront);
        rec.Sprite(a, Vector2.Zero, null, Colour.White, 0f, Vector2.Zero, 1f, SpriteFlip.None, 0.2f);
        rec.Sprite(b, Vector2.Zero, null, Colour.White, 0f, Vector2.Zero, 1f, SpriteFlip.None, 0.8f);
        rec.Sprite(c, Vector2.Zero, null, Colour.White, 0f, Vector2.Zero, 1f, SpriteFlip.None, 0.5f);
        rec.Sprite(d, Vector2.Zero, null, Colour.White, 0f, Vector2.Zero, 1f, SpriteFlip.None, 0.8f);
        rec.End();
        Assert.Equal(new[] { "b", "d", "c", "a" }, rec.Commands.Select(x => ((TrianglesCommand)x).Texture!.Name).ToArray());
    }

    [Fact]
    public void ShapesRecordOneCommandEach()
    {
        var rec = new DrawRecorder();
        rec.Rect(new RectangleF(0, 0, 10, 10), Colour.Red);
        rec.RectOutline(new RectangleF(0, 0, 10, 10), Colour.Green, 2f);
        rec.Line(new Vector2(0, 0), new Vector2(10, 0), 4f, Colour.Blue);
        rec.Circle(new Vector2(5, 5), 3f, Colour.Yellow, 12);
        rec.Polygon(new[] { new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 4), new Vector2(0, 4), new Vector2(-1, 2) }, Colour.Orange);
        rec.Triangles(null, new[] { new Vertex(new Vector2(0, 0), Vector2.Zero, Colour.White), new Vertex(new Vector2(1, 0), Vector2.Zero, Colour.White), new Vertex(new Vector2(0, 1), Vector2.Zero, Colour.White) }, new[] { 0, 1, 2 });

        Assert.Equal(6, rec.Commands.Count);
        var cmds = rec.Commands.Cast<TrianglesCommand>().ToList();
        Assert.Equal(6, cmds[0].Indices.Length);
        Assert.Equal(24, cmds[1].Indices.Length);
        // Line of width 4 along x: corners at y = +2 and -2.
        AssertNear(new Vector2(0, 2), cmds[2].Vertices[0].Position);
        AssertNear(new Vector2(10, -2), cmds[2].Vertices[2].Position);
        Assert.Equal(12 * 3, cmds[3].Indices.Length);
        Assert.Equal(13, cmds[3].Vertices.Length);
        Assert.Equal(3 * 3, cmds[4].Indices.Length);
        Assert.Equal(new[] { 0, 1, 2 }, cmds[5].Indices);
    }

    [Fact]
    public void MeasureTextUsesFixedPerCharWidth()
    {
        var size = new DrawRecorder().MeasureText("abcd", 20f);
        Assert.Equal(4 * 20f * DrawRecorder.CharWidthFactor, size.X);
        Assert.Equal(20f, size.Y);
    }
}
