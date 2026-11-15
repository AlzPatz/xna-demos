using System.Numerics;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// The level-start camera swing, faked in 2D. The original drew each canvas to a render target and
/// showed it as a quad in a perspective 3D scene, swinging the camera in to a close view of the game
/// canvas with a sine ease (docs/surveys/survey-A.md, PhonoJack features 10; the Ape2D canvas code
/// is not in legacy/). Here the level's draw transforms are composed with a matrix that starts as a
/// small, Y-skewed "tilted far quad" about the screen centre and eases to exactly identity.
/// </summary>
public static class PhonoJackSwing
{
    /// <summary>Level updates the swing takes: 1.5 s at 60 Hz (provisional; the survey gives about 0.6 s after a 1 s wait).</summary>
    public const int Steps = 90;

    /// <summary>Scale at the start of the swing (provisional look).</summary>
    public const float StartScale = 0.35f;

    /// <summary>Y-skew (dy per dx) at the start of the swing (provisional look).</summary>
    public const float StartSkew = 0.25f;

    /// <summary>The swing pivots about the screen centre.</summary>
    public static readonly Vector2 Centre = new(PhonoJackDemo.ScreenWidth / 2f, PhonoJackDemo.ScreenHeight / 2f);

    /// <summary>
    /// The swing at <paramref name="progress"/> (0 = start, 1 = done; clamped), sine-eased.
    /// Applied after the level's own transform. Exactly <see cref="Matrix3x2.Identity"/> at 1 and beyond.
    /// </summary>
    public static Matrix3x2 Transform(float progress)
    {
        if (progress >= 1f) return Matrix3x2.Identity;
        float p = Math.Max(0f, progress);
        float eased = 0.5f - 0.5f * MathF.Cos(MathF.PI * p);

        float scale = StartScale + (1f - StartScale) * eased;
        float skew = StartSkew * (1f - eased);

        // Row vectors: translate to the centre, skew y by x, scale, translate back.
        var skewY = new Matrix3x2(1f, skew, 0f, 1f, 0f, 0f);
        return Matrix3x2.CreateTranslation(-Centre)
             * skewY
             * Matrix3x2.CreateScale(scale)
             * Matrix3x2.CreateTranslation(Centre);
    }

    /// <summary>The swing after <paramref name="levelSteps"/> level updates.</summary>
    public static Matrix3x2 AtStep(int levelSteps) => Transform(levelSteps / (float)Steps);
}
