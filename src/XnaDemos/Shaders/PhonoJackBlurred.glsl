#version 450

// PhonoJack post-process "Blurred": port of PixelShaderBlurred,
// legacy/PhonoJack/Beat/Content/ShaderFiles/shaderEffect.fx lines 69-78: the pixel plus the
// pixels 0.004 up-left and down-right in uv, averaged (/3). The original sampler mirrored at the
// edges; Yak2D's custom-shader slots wrap (G5), so the outermost 0.004 picks up the far edge.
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
    c += texture(sampler2D(Texture_Texture, Sampler_Texture), FTex + vec2(0.004));
    c += texture(sampler2D(Texture_Texture, Sampler_Texture), FTex - vec2(0.004));
    fragColor = c / 3.0;
}
