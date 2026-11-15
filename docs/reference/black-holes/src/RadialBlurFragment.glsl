#version 450

// Port of legacy/RadialBlur.fx (ps_2_0, PS_RadialBlur(16)), lines 7-16: a 16-tap radial blur
// about Center, averaged. Compiled at runtime by Yak2D (useSpirvCompile: true); the CPU
// reference of the same maths is GameTest.RadialBlur.SampleCoords.

layout(set = 0, binding = 0) uniform texture2D Texture_Texture;
layout(set = 0, binding = 1) uniform sampler Sampler_Texture;

layout(location = 0) in vec2 FTex;
layout(location = 0) out vec4 fragColor;

// Center's v is the single place the radial centre's v-direction lives; it is mirrored by
// RadialBlur.CentreV in C#. FTex is already corrected per backend and the centre is 0.5,
// so no v-flip is applied.
const vec2 Center = vec2(0.5, 0.5);
const float BlurStart = 1.0;
const float BlurWidth = -0.08;
const int NSamples = 16;

void main()
{
    vec2 texC = FTex - Center;
    vec4 c = vec4(0.0);
    for (int i = 0; i < NSamples; i++)
    {
        float scale = BlurStart + BlurWidth * (float(i) / float(NSamples - 1));
        c += texture(sampler2D(Texture_Texture, Sampler_Texture), texC * scale + Center);
    }
    fragColor = c / float(NSamples);
}
