namespace GameTest;

/// <summary>
/// The one place for every sound's volume and loop flag.
/// Effect volumes come from the readable XACT project: legacy/BHASSound.xap:335,381,427,473
/// set fire, fire2, explosion and exphitast to Volume = -1200 (-12 dB), which is 0.25 linear.
/// Thrusters uses 0.25 and the music cues 1.0. The compiled sound bank shows a loop-forever
/// count on two sounds, but its exact loop flags and volumes are unconfirmed, so these are
/// provisional named constants.
/// </summary>
public static class SoundSettings
{
    public const float IMVolume = 1.0f;
    public const float BGVolume = 1.0f;
    public const float Fire2Volume = 0.25f;
    public const float ThrustersVolume = 0.25f;
    public const float ExplosionVolume = 0.25f;
    public const float ExphitastVolume = 0.25f;

    public const bool IMLoops = true;
    public const bool BGLoops = true;
    /// <summary>One looping voice while Up is held (the original re-cued it every update, 1216).</summary>
    public const bool ThrustersLoops = true;
    public const bool Fire2Loops = false;
    public const bool ExplosionLoops = false;
    public const bool ExphitastLoops = false;

    public static float Volume(string name) => name switch
    {
        "IM" => IMVolume,
        "BG" => BGVolume,
        "fire2" => Fire2Volume,
        "thrusters" => ThrustersVolume,
        "explosion" => ExplosionVolume,
        "exphitast" => ExphitastVolume,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown sound."),
    };

    public static bool Loops(string name) => name switch
    {
        "IM" => IMLoops,
        "BG" => BGLoops,
        "fire2" => Fire2Loops,
        "thrusters" => ThrustersLoops,
        "explosion" => ExplosionLoops,
        "exphitast" => ExphitastLoops,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown sound."),
    };
}
