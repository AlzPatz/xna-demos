using System.Numerics;

namespace XnaDemos.Framework;

/// <summary>One vertex of a 3D canvas quad: world position, normal and texture coordinate (0,0 = top-left of the surface).</summary>
public readonly record struct CanvasVertex(Vector3 Position, Vector3 Normal, Vector2 Uv);

/// <summary>
/// Optional: a demo that also implements this asks the host to show its finished virtual surface
/// (after any <see cref="IPostProcess"/> effect) as a texture on a quad in a perspective 3D scene,
/// as the original Ape2D engine drew its canvases (docs/reference/ape2d-canvas/RenderEngine.cs).
/// Plain data only.
///
/// Host contract: while <see cref="Canvas3DActive"/> is true, the host renders the surface as
/// usual, then draws <see cref="CanvasQuad"/> (6 vertices, two triangles, right-handed world space
/// with <see cref="Canvas3D.Up"/> as up) textured with that surface, seen from
/// <see cref="CameraPosition"/> looking at <see cref="CameraFocus"/> through a perspective of
/// <see cref="FieldOfViewRadians"/>, the surface's width / height as aspect, and
/// <see cref="NearPlane"/> / <see cref="FarPlane"/>, and shows that instead. While it is false
/// (or the demo doesn't implement this) the output is unchanged. A failure in the 3D path is
/// reported once and the frame is shown flat.
/// </summary>
public interface ICanvas3D
{
    bool Canvas3DActive { get; }
    Vector3 CameraPosition { get; }
    Vector3 CameraFocus { get; }
    /// <summary>6 vertices: two triangles.</summary>
    IReadOnlyList<CanvasVertex> CanvasQuad { get; }
    float FieldOfViewRadians { get; }
    float NearPlane { get; }
    float FarPlane { get; }
}

public static class Canvas3D
{
    /// <summary>The camera's up vector: XNA's Vector3.Up (docs/reference/ape2d-canvas/Camera3D.cs:85, :129).</summary>
    public static readonly Vector3 Up = Vector3.UnitY;

    /// <summary>The demo as a 3D canvas request, or null when it has none this frame.</summary>
    public static ICanvas3D? Active(IDemo? demo) =>
        demo is ICanvas3D c && c.Canvas3DActive ? c : null;
}
