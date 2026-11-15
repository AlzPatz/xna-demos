using XnaDemos.Demos.CarHandling.Model;

namespace XnaDemos.Demos.CarHandling;

/// <summary>
/// The looped engine note of Game1.cs (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Game1.cs:
/// load and play at 215-222, pitch from rpm at 311-313).
/// </summary>
public static class EngineSound
{
    /// <summary>Sound name for <see cref="XnaDemos.Framework.ISound"/>.</summary>
    public const string Name = "engine";

    /// <summary>Content.Load&lt;SoundEffect&gt;("engine"), Game1.cs:215; assets/CarPhysicsFarseer/MANIFEST.md (engine.wav).</summary>
    public const string AssetPath = "CarPhysicsFarseer/engine.wav";

    /// <summary>
    /// Playback-rate ratio for an rpm. The original (Game1.cs:311-313) sets
    /// SoundEffectInstance.Pitch = -1 + f with f = 2 * (rpm - f_ENGINE_RPM_MIN) / f_ENGINE_RPM_MAX,
    /// f clamped to at most 2 (rpm range 1000..19000, Car.cs:56-57). XNA's Pitch is in octaves
    /// (-1..+1), and ISound.SetPitch takes a ratio, so ratio = 2^pitch. As in the original there is
    /// no lower clamp.
    /// </summary>
    public static float PitchRatio(float rpm)
    {
        float f = 2.0f * ((rpm - CarModel.EngineRpmMin) / CarModel.EngineRpmMax); // Game1.cs:311
        if (f > 2.0f) f = 2.0f;                                                     // Game1.cs:312
        return MathF.Pow(2.0f, -1.0f + f);                                          // Game1.cs:313, octaves to ratio
    }
}
