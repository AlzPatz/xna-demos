using XnaDemos.Framework;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// The post-process effects PhonoJack can switch on, as embedded shader names
/// (src/XnaDemos/Shaders/&lt;name&gt;.glsl), ported from the techniques in
/// legacy/PhonoJack/Beat/Content/ShaderFiles/shaderEffect.fx. The original's key bindings are not
/// in legacy/, so keys 1-7 pick them and 0 turns the effect off.
/// </summary>
public static class PhonoJackShaders
{
    public const string Textured = "PhonoJackTextured";
    public const string Negative = "PhonoJackNegative";
    public const string GrayScale = "PhonoJackGrayScale";
    public const string Blurred = "PhonoJackBlurred";
    public const string MovingWavy = "PhonoJackMovingWavy";
    public const string SpotLight = "PhonoJackSpotLight";
    public const string Test = "PhonoJackTest";

    /// <summary>Key that clears the effect.</summary>
    public const Key OffKey = Key.D0;

    public static IReadOnlyDictionary<Key, string> ByKey { get; } = new Dictionary<Key, string>
    {
        [Key.D1] = Textured,
        [Key.D2] = Negative,
        [Key.D3] = GrayScale,
        [Key.D4] = Blurred,
        [Key.D5] = MovingWavy,
        [Key.D6] = SpotLight,
        [Key.D7] = Test,
    };

    /// <summary>Every shader name, in key order.</summary>
    public static IReadOnlyList<string> All { get; } = new[] { Textured, Negative, GrayScale, Blurred, MovingWavy, SpotLight, Test };
}
