using System.Numerics;

namespace GameTest;

/// <summary>
/// CPU reference of legacy/RadialBlur.fx lines 7-16 (PS_RadialBlur, compiled with nsamples = 16
/// at line 24), the maths the embedded Shaders/RadialBlurFragment.glsl runs on the GPU.
/// No Yak2D here; YakHost owns the shader stage.
/// </summary>
public static class RadialBlur
{
    /// <summary>Name passed to Yak2D's CreateCustomShaderStage: no folder, no extension.</summary>
    public const string ShaderName = "RadialBlurFragment";

    /// <summary>nsamples (.fx line 24).</summary>
    public const int Samples = 16;

    /// <summary>BlurStart (.fx line 4).</summary>
    public const float BlurStart = 1.0f;

    /// <summary>BlurWidth (.fx line 5).</summary>
    public const float BlurWidth = -0.08f;

    /// <summary>Center.x (.fx line 3).</summary>
    public const float CentreU = 0.5f;

    /// <summary>Center.y (.fx line 3). Mirrors the shader's Center v, the one place its v-direction lives.</summary>
    public const float CentreV = 0.5f;

    /// <summary>
    /// The <see cref="Samples"/> texture coordinates the blur averages for <paramref name="uv"/>:
    /// (uv − centre) · scale + centre, scale = BlurStart + BlurWidth · (i / (Samples − 1)) (.fx 9-14).
    /// </summary>
    public static Vector2[] SampleCoords(Vector2 uv)
    {
        var centre = new Vector2(CentreU, CentreV);
        var texC = uv - centre;
        var taps = new Vector2[Samples];
        for (int i = 0; i < Samples; i++)
        {
            float scale = BlurStart + BlurWidth * (i / (float)(Samples - 1));
            taps[i] = texC * scale + centre;
        }
        return taps;
    }
}
