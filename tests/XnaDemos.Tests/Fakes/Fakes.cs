using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Tests;

/// <summary>Settable device state for headless tests (demo tests may reuse it).</summary>
public sealed class FakeInputSource : IInputSource
{
    public HashSet<Key> Keys { get; } = new();
    public HashSet<MouseButton> MouseButtons { get; } = new();
    public HashSet<PadButton> PadButtons { get; } = new();

    public Vector2 MousePosition { get; set; }
    public float MouseWheelTotal { get; set; }
    public Vector2 LeftStick { get; set; }
    public Vector2 RightStick { get; set; }
    public float LeftTrigger { get; set; }
    public float RightTrigger { get; set; }

    public bool IsKeyDown(Key key) => Keys.Contains(key);
    public bool IsMouseButtonDown(MouseButton button) => MouseButtons.Contains(button);
    public bool IsPadButtonDown(PadButton button) => PadButtons.Contains(button);
}

/// <summary>Records every ISound call.</summary>
public sealed class FakeSound : ISound
{
    public List<string> Calls { get; } = new();
    public int StopAllCount { get; private set; }

    public void Load(string name, string assetPath, bool loop) => Calls.Add($"Load {name} {assetPath} {loop}");
    public void Play(string name) => Calls.Add($"Play {name}");
    public void Stop(string name) => Calls.Add($"Stop {name}");
    public void SetVolume(string name, float volume) => Calls.Add($"SetVolume {name} {volume}");
    public void SetPitch(string name, float pitch) => Calls.Add($"SetPitch {name} {pitch}");

    public void StopAll()
    {
        StopAllCount++;
        Calls.Add("StopAll");
    }
}

public sealed record FakeTexture(string Name, int Width, int Height) : ITexture;

/// <summary>BH's recording backend, plus SetPitch.</summary>
public sealed class RecordingSoundBackend : ISoundBackend
{
    public sealed record LoadCall(string Name, string Path, bool Loop, float Volume);

    public List<LoadCall> Loads { get; } = new();
    public List<string> Played { get; } = new();
    public List<string> Stopped { get; } = new();
    public List<(string Name, float Pitch)> Pitches { get; } = new();
    public int Updates { get; private set; }
    public bool Disposed { get; private set; }

    public void Load(string name, string path, bool loop, float volume) => Loads.Add(new LoadCall(name, path, loop, volume));
    public void Play(string name) => Played.Add(name);
    public void Stop(string name) => Stopped.Add(name);
    public void SetVolume(string name, float volume) { }
    public void SetPitch(string name, float pitch) => Pitches.Add((name, pitch));
    public void SetLoop(string name, bool loop) { }
    public void SetMasterVolume(float volume) { }
    public void Update() => Updates++;
    public void Dispose() => Disposed = true;
}
