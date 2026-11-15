namespace GameTest;

/// <summary>
/// Turns variable frame times into whole fixed 60 Hz steps, matching XNA's
/// fixed-timestep Update where ElapsedGameTime was always 1/60 s.
/// </summary>
public sealed class FixedStepClock
{
    public const float StepSeconds = 1f / 60f;
    public const float MaxFrameSeconds = 0.1f;

    private double _acc;

    /// <summary>Adds a frame's elapsed seconds and returns how many fixed steps to run.</summary>
    public int Advance(float dt)
    {
        if (float.IsNaN(dt) || dt < 0f) dt = 0f;
        if (dt > MaxFrameSeconds) dt = MaxFrameSeconds;

        _acc += dt;
        int steps = (int)Math.Floor((_acc + 1e-6) / StepSeconds);
        _acc -= steps * (double)StepSeconds;
        if (_acc < 0) _acc = 0;
        return steps;
    }
}
