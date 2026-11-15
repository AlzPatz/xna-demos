using System.Numerics;

namespace XnaDemos.Demos.Shmup;

/// <summary>Port of legacy/Shmup/PhonoSmush/Camera.cs as used by LevelDirector.Draw.</summary>
internal static class ShmupCamera
{
    /// <summary>Camera position. legacy LevelDirector.cs:196</summary>
    internal static readonly Vector2 Position = new(640, 360);
    /// <summary>Zoom out. legacy LevelDirector.cs:199</summary>
    internal const float Zoom = 0.75f;
    /// <summary>Screen centre the camera recentres on: 1280 * 0.5, 720 * 0.5. legacy Camera.cs:58</summary>
    internal static readonly Vector2 ScreenCentre = new(1280 * 0.5f, 720 * 0.5f);

    /// <summary>
    /// translate(-pos) * rotate(rotation) * scale(zoom) * translate(screen centre). legacy Camera.cs:54-58.
    /// System.Numerics uses the same row-vector convention as XNA's Matrix, so the multiplication
    /// order stays as in the original.
    /// </summary>
    internal static Matrix3x2 Transform(float rotation) =>
        Matrix3x2.CreateTranslation(-Position.X, -Position.Y) *
        Matrix3x2.CreateRotation(rotation) *
        Matrix3x2.CreateScale(Zoom) *
        Matrix3x2.CreateTranslation(ScreenCentre.X, ScreenCentre.Y);
}
