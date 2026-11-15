#version 450

// PhonoJack post-process "Test" (distortion): port of PixelShaderTest,
// legacy/PhonoJack/Beat/Content/ShaderFiles/shaderEffect.fx lines 49-54: each pixel samples at
// uv + (dist.rg - 0.5) * 0.012, where dist came from xDistortionTexture.
// That texture's generator (Ape2D's DistortionTextureHandler) is not in legacy/, so the
// distortion value is computed here instead: dist = 0.5 + 0.5 * (sin(v * 40 + t), cos(u * 40 + t)),
// moving with the timer. The 0.012 scale is the original's; the 40 and the t rate are
// provisional stand-ins. This keeps the stage to one texture slot (G2).
// Compiled at runtime (useSpirvCompile: true); unproven until a live --capture.

layout(set = 0, binding = 0) uniform texture2D Texture_Texture;
layout(set = 0, binding = 1) uniform sampler Sampler_Texture;

// Shared by every PhonoJack shader: P = (timer ms, mouse u, mouse v, 0).
layout(set = 1, binding = 0) uniform Params { vec4 P; };

layout(location = 0) in vec2 FTex;
layout(location = 0) out vec4 fragColor;

void main()
{
    float t = P.x / 300.0;
    vec2 dist = vec2(0.5) + vec2(sin(FTex.y * 40.0 + t), cos(FTex.x * 40.0 + t)) * 0.5;
    vec2 uv = FTex + (dist - vec2(0.5)) * 0.012;
    fragColor = texture(sampler2D(Texture_Texture, Sampler_Texture), uv);
}
