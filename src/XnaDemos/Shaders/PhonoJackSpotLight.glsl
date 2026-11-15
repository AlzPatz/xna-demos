#version 450

// PhonoJack post-process "SpotLight": port of PixelShaderSpotLight,
// legacy/PhonoJack/Beat/Content/ShaderFiles/shaderEffect.fx lines 162-168:
// brightness = 0.2 * rsqrt(dx^2 + (0.562 * dy)^2) from the mouse, colour - colour / brightness.
// 0.562 = 720 / 1280, so the light is round on screen. The original also darkened alpha; alpha
// is kept here (see PhonoJackNegative.glsl).
// Compiled at runtime (useSpirvCompile: true); unproven until a live --capture.

layout(set = 0, binding = 0) uniform texture2D Texture_Texture;
layout(set = 0, binding = 1) uniform sampler Sampler_Texture;

// Shared by every PhonoJack shader: P = (timer ms, mouse u, mouse v, 0); mouse v is top-down.
layout(set = 1, binding = 0) uniform Params { vec4 P; };

layout(location = 0) in vec2 FTex;
layout(location = 0) out vec4 fragColor;

void main()
{
    float mousex = P.y;
    float mousey = P.z;

    // G6: FTex.y is top-down on Vulkan and bottom-up on GL; the mouse v is top-down.
    float v = FTex.y;
#if YAK2D_TEXTURE_ROWS_BOTTOM_UP
    v = 1.0 - v;
#endif

    float dx = mousex - FTex.x;
    float dy = 0.562 * (mousey - v);
    float brightness = 0.2 * inversesqrt(dx * dx + dy * dy);
    vec4 c = texture(sampler2D(Texture_Texture, Sampler_Texture), FTex);
    fragColor = vec4(c.rgb - (c.rgb / brightness), c.a);
}
