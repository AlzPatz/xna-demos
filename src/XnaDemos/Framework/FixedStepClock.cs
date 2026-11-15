namespace XnaDemos.Framework;

/// <summary>
/// Turns variable frame times into whole fixed steps of 1/stepHz seconds, matching XNA's
/// fixed-timestep Update. stepHz 0 means one step per frame whose length is the frame time
/// clamped to <see cref="MaxFrameSeconds"/>.
/// </summary>
public sealed class FixedStepClock
{
    public const float MaxFrameSeconds = 0.1f;

    private double _acc;

    public FixedStepClock(int stepHz)
    {
        if (stepHz < 0) throw new ArgumentOutOfRangeException(nameof(stepHz), stepHz, "stepHz must be 0 or more.");
        StepHz = stepHz;
        StepSeconds = stepHz > 0 ? 1f / stepHz : 0f;
    }

    public int StepHz { get; }

    public bool IsVariable => StepHz == 0;

    /// <summary>dt for each step: 1/stepHz, or for stepHz 0 the clamped time of the last frame.</summary>
    public float StepSeconds { get; private set; }

    /// <summary>Adds a frame's elapsed seconds and returns how many steps to run.</summary>
    public int Advance(float dt)
    {
        if (float.IsNaN(dt) || dt < 0f) dt = 0f;
        if (dt > MaxFrameSeconds) dt = MaxFrameSeconds;

        if (IsVariable)
        {
            if (dt <= 0f) return 0;
            StepSeconds = dt;
            return 1;
        }

        _acc += dt;
        int steps = (int)Math.Floor((_acc + 1e-6) / StepSeconds);
        _acc -= steps * (double)StepSeconds;
        if (_acc < 0) _acc = 0;
        return steps;
    }
}
