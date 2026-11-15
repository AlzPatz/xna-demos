#version 450

// PhonoJack post-process "MovingWavy": port of PixelShaderMovingWavy,
// legacy/PhonoJack/Beat/Content/ShaderFiles/shaderEffect.fx lines 142-149:
// y += sin(x * 18 + timer / 70) * 0.005, timer in milliseconds.
// The wave only depends on x, so FTex's per-backend v direction (G6) only flips which way the
// rows shift, not the shape.
// Compiled at runtime (useSpirvCompile: true); unproven until a live --capture.

layout(set = 0, binding = 0) uniform texture2D Texture_Texture;
layout(set = 0, binding = 1) uniform sampler Sampler_Texture;

// Shared by every PhonoJack shader: P = (timer ms, mouse u, mouse v, 0).
layout(set = 1, binding = 0) uniform Params { vec4 P; };

layout(location = 0) in vec2 FTex;
layout(location = 0) out vec4 fragColor;

void main()
{
    float timer = P.x;
    float x = FTex.x;
    float y = FTex.y + sin((x * 18.0) + (timer / 70.0)) * 0.005;
    fragColor = texture(sampler2D(Texture_Texture, Sampler_Texture), vec2(x, y));
}
