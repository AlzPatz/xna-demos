using MiniAudioEx.Core.StandardAPI;

namespace XnaDemos.Host;

/// <summary>MiniAudioEx 3.3.0 backend (BH's, plus SetPitch). The only file in the app that touches MiniAudioEx.</summary>
public sealed class MiniAudioSoundBackend : XnaDemos.Framework.ISoundBackend
{
    // Looping music needs one voice; effects overlap (rapid fire, several explosions).
    private const int LoopVoices = 1;
    private const int EffectVoices = 8;

    private sealed class Entry
    {
        public required AudioClip Clip;
        public required AudioSource Source;
        public bool Loop;
    }

    private readonly Dictionary<string, Entry> _sounds = new();
    private bool _disposed;

    public MiniAudioSoundBackend()
    {
        AudioContext.Initialize(44100, 2);
    }

    public void Load(string name, string path, bool loop, float volume)
    {
        // AudioClip's second parameter is streamFromDisk. Files over 1 MB stream from disk; everything
        // else, looping or not, is decoded into memory (SoundStreaming.ShouldStream decides by size).
        var stream = XnaDemos.Framework.SoundStreaming.ShouldStream(new FileInfo(path).Length);
        var clip = new AudioClip(path, stream);
        var source = new AudioSource(loop ? LoopVoices : EffectVoices);
        source.Volume = volume;
        source.Loop = loop;
        _sounds[name] = new Entry { Clip = clip, Source = source, Loop = loop };
    }

    public void Play(string name)
    {
        if (!_sounds.TryGetValue(name, out var e)) return;
        if (e.Loop) e.Source.Play(e.Clip);
        else e.Source.PlayOneShot(e.Clip);
    }

    public void Stop(string name)
    {
        if (_sounds.TryGetValue(name, out var e)) e.Source.Stop();
    }

    public void SetVolume(string name, float volume)
    {
        if (_sounds.TryGetValue(name, out var e)) e.Source.Volume = volume;
    }

    public void SetPitch(string name, float pitch)
    {
        // AudioSource.Pitch exists in 3.3.0 (ticket).
        if (_sounds.TryGetValue(name, out var e)) e.Source.Pitch = pitch;
    }

    public void SetLoop(string name, bool loop)
    {
        if (!_sounds.TryGetValue(name, out var e)) return;
        e.Loop = loop;
        e.Source.Loop = loop;
    }

    public void SetMasterVolume(float volume)
    {
        AudioContext.MasterVolume = volume;
    }

    public void Update()
    {
        if (!_disposed) AudioContext.Update();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _sounds.Clear();
        AudioContext.Deinitialize();
    }
}
