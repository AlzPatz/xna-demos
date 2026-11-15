namespace XnaDemos.Framework;

/// <summary>
/// Optional: a demo that also implements this asks the host to run one fragment shader over its
/// finished virtual surface before the letterbox copy. Plain data only.
///
/// Host contract: <see cref="ShaderName"/> is the embedded shader's file name without folder or
/// extension (src/XnaDemos/Shaders/&lt;name&gt;.glsl, embedded as XnaDemos.Shaders.&lt;name&gt;.glsl);
/// null means no post-process. <see cref="Params"/> holds at most 4 floats, zero-padded into one
/// vec4 uniform block named "Params" (GLSL: <c>layout(set = 1, binding = 0) uniform Params { vec4 P; };</c>);
/// floats past the fourth are ignored. A shader that fails to build or take its uniform is
/// reported once and the frame is shown unprocessed.
/// </summary>
public interface IPostProcess
{
    string? ShaderName { get; }
    float[] Params { get; }
}

public static class PostProcess
{
    /// <summary>Most floats the host passes to a post-process shader (one vec4).</summary>
    public const int MaxParams = 4;

    /// <summary>The demo as a post-process request, or null when it has none this frame.</summary>
    public static IPostProcess? Active(IDemo? demo) =>
        demo is IPostProcess p && p.ShaderName != null ? p : null;
}
