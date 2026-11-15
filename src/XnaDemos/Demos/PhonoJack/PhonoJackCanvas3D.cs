using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// The level-start 3D canvas swing, ported from the original Ape2D engine (2010,
/// docs/reference/ape2d-canvas/): the game is drawn to a render target, shown as a slightly tilted
/// quad in a perspective 3D scene, and the camera eases from the start pose to the game pose.
/// The host draws it through <see cref="ICanvas3D"/>; this class holds the original's values.
/// </summary>
public static class PhonoJackCanvas3D
{
    /// <summary>Start camera position, "/Properties/start" position (Camera3D.xml:7, read at Engine.cs:144).</summary>
    public static readonly Vector3 StartPosition = new(0f, 0f, 0f);
    /// <summary>Start camera focus, "/Properties/start" focus (Camera3D.xml:7, read at Engine.cs:145).</summary>
    public static readonly Vector3 StartFocus = new(0f, 0f, -100f);
    /// <summary>Game camera position, "/Properties/game" position (Camera3D.xml:8, read at Engine.cs:146).</summary>
    public static readonly Vector3 GamePosition = new(0.563f, 0.7f, -2.85f);
    /// <summary>Game camera focus, "/Properties/game" focus (Camera3D.xml:8, read at Engine.cs:147).</summary>
    public static readonly Vector3 GameFocus = new(11f, 0.7f, -100f);

    /// <summary>Field of view, MathHelper.PiOver4 (Camera3D.cs:25, used at :79).</summary>
    public const float ViewAngle = MathF.PI / 4f;
    /// <summary>Near clipping plane (Camera3D.cs:27, used at :79).</summary>
    public const float NearPlane = 0.0001f;
    /// <summary>Far clipping plane (Camera3D.cs:28, used at :79). The aspect is the target's width / height (:77).</summary>
    public const float FarPlane = 1000f;

    /// <summary>Seconds the camera waits at the start pose before easing (Camera3D.cs:69, used at :105-106).</summary>
    public const float TotalWait = 1.0f;
    /// <summary>Divides the elapsed seconds added to the ease angle (Camera3D.cs:67, used at :114).</summary>
    public const float SpeedScaler = 0.2f;
    /// <summary>The ease angle's start, -MathHelper.PiOver2 (Camera3D.cs:65); it stops at +PiOver2 (:115).</summary>
    public const float StartTimeCount = -MathF.PI / 2f;

    /// <summary>World units per game pixel for the game canvas quad (GameCanvasManager.cs:110).</summary>
    public const float WorldScalingFactor = 0.001454f;

    /// <summary>XNA's Vector3.Forward, every vertex's normal (GameCanvasManager.cs:115-130).</summary>
    public static readonly Vector3 Normal = new(0f, 0f, -1f);

    /// <summary>
    /// The game canvas quad for a <paramref name="resX"/> x <paramref name="resY"/> engine resolution
    /// (GameCanvasManager.cs:104-130): half sizes res * 0.001454 / 2, offset +0.7 on x and y, the left
    /// edge at z -4.2 and the right at z -4 (so slightly tilted). Expanded through the original
    /// indices 0,1,2 / 0,3,1 (BaseCanvasManager.cs:97-102) over vertices[0] = TL, [1] = BR,
    /// [2] = BL, [3] = TR, giving TL, BR, BL, TL, TR, BR.
    /// </summary>
    public static CanvasVertex[] Quad(int resX, int resY)
    {
        float hw = resX * WorldScalingFactor / 2.0f;
        float hh = resY * WorldScalingFactor / 2.0f;

        var tl = new CanvasVertex(new Vector3(-hw + 0.7f, hh + 0.7f, -4.2f), Normal, new Vector2(0, 0)); // :113-115
        var tr = new CanvasVertex(new Vector3(hw + 0.7f, hh + 0.7f, -4f), Normal, new Vector2(1, 0));    // :118-120
        var bl = new CanvasVertex(new Vector3(-hw + 0.7f, -hh + 0.7f, -4.2f), Normal, new Vector2(0, 1)); // :123-125
        var br = new CanvasVertex(new Vector3(hw + 0.7f, -hh + 0.7f, -4f), Normal, new Vector2(1, 1));    // :128-130

        var v = new[] { tl, br, bl, tr };
        short[] indices = { 0, 1, 2, 0, 3, 1 };
        var quad = new CanvasVertex[indices.Length];
        for (int i = 0; i < indices.Length; i++) quad[i] = v[indices[i]];
        return quad;
    }
}

/// <summary>
/// The camera's move from the start pose to the game pose: Camera3D.UpdateCamera with lookatgame
/// true (docs/reference/ape2d-canvas/Camera3D.cs:95-131, the lg branch at :98-120). It waits
/// <see cref="PhonoJackCanvas3D.TotalWait"/> s, then eases position and focus by
/// (sin(timecount) + 1) / 2 as timecount runs from -PI/2 to PI/2 at dt / 0.2 per step.
///
/// Timing deviation: the original stepped once per draw with the real elapsed time; here it is
/// stepped once per fixed level update with that update's dt.
/// </summary>
public sealed class PhonoJackCanvasCamera
{
    /// <summary>Camera3D.cs:62: true while waiting at the start pose.</summary>
    public bool JustChangedFocus { get; private set; } = true;
    /// <summary>Camera3D.cs:68.</summary>
    public float WaitCount { get; private set; }
    /// <summary>Camera3D.cs:65.</summary>
    public float TimeCount { get; private set; } = PhonoJackCanvas3D.StartTimeCount;
    /// <summary>Camera3D.cs:66: 0 at the start pose, 1 at the game pose.</summary>
    public float ScaleCount { get; private set; }

    public Vector3 Position { get; private set; } = PhonoJackCanvas3D.StartPosition;
    public Vector3 Focus { get; private set; } = PhonoJackCanvas3D.StartFocus;

    /// <summary>The original's loop condition (cameraposition != tp, Camera3D.cs:112) has ended.</summary>
    public bool Done => Position == PhonoJackCanvas3D.GamePosition;

    /// <summary>One step of Camera3D.cs:98-120 with <paramref name="dt"/> seconds elapsed.</summary>
    public void Step(float dt)
    {
        var startPos = PhonoJackCanvas3D.StartPosition;
        var startFocus = PhonoJackCanvas3D.StartFocus;
        var moveView = PhonoJackCanvas3D.GamePosition - startPos;   // :102
        var moveFocus = PhonoJackCanvas3D.GameFocus - startFocus;   // :103

        if (JustChangedFocus)
        {
            WaitCount += dt; // :105
            if (WaitCount > PhonoJackCanvas3D.TotalWait) // :106-110
            {
                JustChangedFocus = false;
                WaitCount = 0;
            }
        }
        else if (Position != PhonoJackCanvas3D.GamePosition) // :112
        {
            TimeCount += dt / PhonoJackCanvas3D.SpeedScaler; // :114
            if (TimeCount >= MathF.PI / 2f) TimeCount = MathF.PI / 2f; // :115

            ScaleCount = (float)((Math.Sin(TimeCount) + 1.0f) / 2.0f); // :117
            Position = startPos + new Vector3(ScaleCount * moveView.X, ScaleCount * moveView.Y, ScaleCount * moveView.Z);       // :118
            Focus = startFocus + new Vector3(ScaleCount * moveFocus.X, ScaleCount * moveFocus.Y, ScaleCount * moveFocus.Z);   // :119
        }
    }

    /// <summary>Jumps to the game pose (tests that skip the swing).</summary>
    public void Finish()
    {
        JustChangedFocus = false;
        WaitCount = 0;
        TimeCount = MathF.PI / 2f;
        ScaleCount = 1f;
        Position = PhonoJackCanvas3D.GamePosition;
        Focus = PhonoJackCanvas3D.GameFocus;
    }
}
