using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Capture;

/// <summary>
/// One stretch of a capture script: from fixed step <see cref="From"/> up to, not including,
/// <see cref="To"/>, these keys and mouse buttons are held. <see cref="Mouse"/>, when given, is the
/// mouse position in the demo's virtual pixels from <see cref="From"/> on (until a later span gives
/// another).
/// </summary>
public sealed record ScriptSpan(int From, int To, IReadOnlyList<Key> Keys, IReadOnlyList<MouseButton> Buttons, Vector2? Mouse);

/// <summary>What a script holds on one fixed step; the mouse is in the demo's virtual pixels.</summary>
public readonly record struct ScriptFrame(IReadOnlySet<Key> Keys, IReadOnlySet<MouseButton> Buttons, Vector2 Mouse);

/// <summary>
/// A demo's capture timeline, keyed by fixed-step frame number: frame 0 is the first fixed step
/// after the demo is launched (<c>--demo &lt;id&gt;</c>). <see cref="ActionFrame"/> is the step to
/// take the action shot at: <c>--capture &lt;dir&gt; --frames &lt;ActionFrame&gt; --script</c>
/// runs frames 0 to ActionFrame - 1 and saves the last one.
/// </summary>
public sealed class CaptureScript
{
    private readonly ScriptSpan[] _spans;

    public CaptureScript(string demoId, int actionFrame, IReadOnlyList<ScriptSpan> spans)
    {
        if (actionFrame <= 0) throw new ArgumentOutOfRangeException(nameof(actionFrame), actionFrame, "ActionFrame must be positive.");
        DemoId = demoId;
        ActionFrame = actionFrame;
        _spans = spans.ToArray();
    }

    public string DemoId { get; }
    public int ActionFrame { get; }
    public IReadOnlyList<ScriptSpan> Spans => _spans;

    /// <summary>
    /// The keys and buttons held on <paramref name="frame"/> (every span covering it), and the
    /// latest mouse position given at or before it ((0,0) before any).
    /// </summary>
    public ScriptFrame At(int frame)
    {
        var keys = new HashSet<Key>();
        var buttons = new HashSet<MouseButton>();
        Vector2 mouse = Vector2.Zero;
        int mouseFrom = int.MinValue;

        foreach (var s in _spans)
        {
            if (s.From > frame) continue;
            if (s.Mouse is Vector2 m && s.From >= mouseFrom)
            {
                mouse = m;
                mouseFrom = s.From;
            }
            if (frame >= s.To) continue;
            keys.UnionWith(s.Keys);
            buttons.UnionWith(s.Buttons);
        }
        return new ScriptFrame(keys, buttons, mouse);
    }
}

/// <summary>Builds a <see cref="CaptureScript"/>; every method adds spans in frame numbers.</summary>
internal sealed class ScriptBuilder
{
    private readonly List<ScriptSpan> _spans = new();

    /// <summary>Holds <paramref name="keys"/> on frames [from, to).</summary>
    public ScriptBuilder Hold(int from, int to, params Key[] keys)
    {
        _spans.Add(new ScriptSpan(from, to, keys, Array.Empty<MouseButton>(), null));
        return this;
    }

    /// <summary>Holds <paramref name="key"/> for the one frame <paramref name="frame"/>.</summary>
    public ScriptBuilder Tap(int frame, Key key) => Hold(frame, frame + 1, key);

    /// <summary>Moves the mouse to <paramref name="at"/> on <paramref name="frame"/>, no button.</summary>
    public ScriptBuilder MouseAt(int frame, Vector2 at)
    {
        _spans.Add(new ScriptSpan(frame, frame + 1, Array.Empty<Key>(), Array.Empty<MouseButton>(), at));
        return this;
    }

    /// <summary>The left button down for the one frame <paramref name="frame"/>, at <paramref name="at"/>.</summary>
    public ScriptBuilder Click(int frame, Vector2 at)
    {
        _spans.Add(new ScriptSpan(frame, frame + 1, Array.Empty<Key>(), new[] { MouseButton.Left }, at));
        return this;
    }

    /// <summary>
    /// The left button held on frames [from, to), the mouse going in a straight line from
    /// <paramref name="start"/> (frame <paramref name="from"/>) to <paramref name="end"/> (frame to - 1).
    /// </summary>
    public ScriptBuilder Drag(int from, int to, Vector2 start, Vector2 end)
    {
        int n = to - from;
        for (int i = 0; i < n; i++)
        {
            float t = n > 1 ? i / (float)(n - 1) : 1f;
            _spans.Add(new ScriptSpan(from + i, from + i + 1, Array.Empty<Key>(), new[] { MouseButton.Left },
                Vector2.Lerp(start, end, t)));
        }
        return this;
    }

    public CaptureScript Build(string demoId, int actionFrame) => new(demoId, actionFrame, _spans);
}
