namespace XnaDemos.Framework;

/// <summary>
/// Decides whether a sound file is streamed from disk or decoded into memory. The choice is by
/// file size only, not by looping: a short looping clip (e.g. the 23 512-byte engine.wav, 0.1 s)
/// streamed from disk would re-seek its decoder at every wrap and stutter.
/// </summary>
public static class SoundStreaming
{
    /// <summary>Files larger than this many bytes are streamed; anything this size or smaller is decoded into memory.</summary>
    public const long StreamThresholdBytes = 1_000_000;

    public static bool ShouldStream(long bytes) => bytes > StreamThresholdBytes;
}
