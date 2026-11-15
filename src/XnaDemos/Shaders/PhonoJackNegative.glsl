#version 450

// PhonoJack post-process "Negative": port of PixelShaderNegative,
// legacy/PhonoJack/Beat/Content/ShaderFiles/shaderEffect.fx lines 63-67 (1 - colour).
// The original also inverted alpha, which XNA's back buffer ignored; here alpha is kept so
// the letterbox copy shows the result whatever it does with alpha.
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
    fragColor = vec4(1.0 - c.rgb, c.a);
}
