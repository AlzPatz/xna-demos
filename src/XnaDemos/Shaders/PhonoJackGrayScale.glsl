#version 450

// PhonoJack post-process "GrayScale": port of PixelShaderGrayScale,
// legacy/PhonoJack/Beat/Content/ShaderFiles/shaderEffect.fx lines 80-85
// (dot of the colour with 0.3, 0.59, 0.11). The original broadcast the grey into alpha too;
// alpha is kept here (see PhonoJackNegative.glsl).
// Compiled at runtime (useSpirvCompile: true); unproven until a live --capture.

layout(set = 0, binding = 0) uniform texture2D Texture_Texture;
layout(set = 0, binding = 1) uniform sampler Sampler_Texture;

// Shared by every PhonoJack shader: P = (timer ms, mouse u, mouse v, 0). Unused here.
layout(set = 1, binding = 0) uniform Params { vec4 P; };

layout(location = 0) in vec2 FTex;
layout(location = 0) out vec4 fragColor;

void main()
{
    vec4 c = texture(sampler2D(Texture_Texture, Sampler_Texture), FTex);
    float grey = dot(c.rgb, vec3(0.3, 0.59, 0.11));
    fragColor = vec4(grey, grey, grey, c.a);
}
